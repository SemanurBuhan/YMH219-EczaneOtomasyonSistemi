using System.Threading.Channels;
using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.Zaman;

namespace Liganta.Core.MalKabul;

public sealed class MalKabulOturumu : IMalKabulOturumu
{
    public const string TekrarOkutmaMesaji = "Bu kutu zaten okutuldu.";

    public const string BeklenmeyenHataMesaji = "Kutu stoğa kaydedilemedi. Kutuyu yeniden okutun; sorun sürerse bağlantıyı kontrol edin.";

    private readonly IStokServisi _stokServisi;
    private readonly IKarekodCozucu _cozucu;
    private readonly TimeProvider _saat;
    private readonly Channel<int> _kuyruk;
    private readonly List<MalKabulSatiri> _satirlar = [];
    private readonly Dictionary<string, int> _okutulanKutular = new(StringComparer.Ordinal);
    private readonly Lock _kilit = new();
    private readonly Task _isci;
    private TaskCompletionSource? _bosalma;
    private int _bekleyenSayisi;
    private bool _kapatildi;

    public event EventHandler<MalKabulSatiriOlayBilgisi>? SatirArkaPlandaGuncellendi;

    public MalKabulOturumu(IStokServisi stokServisi, IKarekodCozucu cozucu, TimeProvider saat)
        : this(stokServisi, cozucu, saat, HerkeseIzinVerenYetkiDenetleyici.Ornek)
    {
    }

    public MalKabulOturumu(IStokServisi stokServisi, IKarekodCozucu cozucu, TimeProvider saat, IYetkiDenetleyici yetki)
    {
        ArgumentNullException.ThrowIfNull(stokServisi);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(yetki);
        yetki.Gerektir(Yetki.MalKabul);
        _stokServisi = stokServisi;
        _cozucu = cozucu;
        _saat = saat;
        _kuyruk = Channel.CreateUnbounded<int>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
        _isci = Task.Run(IsciCalistirAsync);
    }

    public IReadOnlyList<MalKabulSatiri> Satirlar
    {
        get
        {
            lock (_kilit)
            {
                return _satirlar.ToArray();
            }
        }
    }

    public MalKabulOzeti Ozet
    {
        get
        {
            lock (_kilit)
            {
                return OzetHesapla();
            }
        }
    }

    private DateTime Simdi => TurkiyeSaati.SimdiUtc(_saat);

    public MalKabulSatiri Okut(string hamKarekod, decimal alisFiyati)
    {
        ArgumentNullException.ThrowIfNull(hamKarekod);
        if (alisFiyati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(alisFiyati), alisFiyati, "Alış fiyatı negatif olamaz.");
        }

        var simdi = Simdi;
        KarekodBilgisi? bilgi = null;
        string? cozmeHatasi = null;
        try
        {
            bilgi = _cozucu.Coz(hamKarekod);
        }
        catch (GecersizKarekodHatasi hata)
        {
            cozmeHatasi = hata.Message;
        }

        lock (_kilit)
        {
            ObjectDisposedException.ThrowIf(_kapatildi, this);

            var siraNo = _satirlar.Count + 1;
            var satir = MalKabulSatiri.Bekleyen(siraNo, hamKarekod.Trim(), alisFiyati, simdi, bilgi);

            if (cozmeHatasi is not null)
            {
                satir = satir.HataVer(cozmeHatasi, simdi);
                _satirlar.Add(satir);
                return satir;
            }

            var anahtar = satir.KutuAnahtari!;
            if (_okutulanKutular.TryGetValue(anahtar, out var oncekiSiraNo))
            {
                satir = satir.HataVer($"{TekrarOkutmaMesaji} Listede {oncekiSiraNo}. sırada.", simdi);
                _satirlar.Add(satir);
                return satir;
            }

            _okutulanKutular[anahtar] = siraNo;
            _satirlar.Add(satir);
            _bekleyenSayisi++;
            _kuyruk.Writer.TryWrite(siraNo);
            return satir;
        }
    }

    public Task TumuIsleninceyeKadarBekleAsync(CancellationToken iptal = default)
    {
        Task bekleme;
        lock (_kilit)
        {
            if (_bekleyenSayisi == 0)
            {
                return Task.CompletedTask;
            }
            _bosalma ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            bekleme = _bosalma.Task;
        }
        return bekleme.WaitAsync(iptal);
    }

    public async ValueTask DisposeAsync()
    {
        lock (_kilit)
        {
            _kapatildi = true;
        }
        _kuyruk.Writer.TryComplete();
        await _isci.ConfigureAwait(false);
    }

    private async Task IsciCalistirAsync()
    {
        await foreach (var siraNo in _kuyruk.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            MalKabulSatiri satir;
            lock (_kilit)
            {
                satir = _satirlar[siraNo - 1];
            }

            MalKabulSatiri sonuc;
            try
            {
                var giris = await _stokServisi.KarekodlaGirisYapAsync(satir.HamKarekod, satir.AlisFiyati).ConfigureAwait(false);
                sonuc = satir.KabulEt(giris, Simdi);
            }
            catch (Exception hata)
            {
                sonuc = satir.HataVer(HataMesajiOlustur(hata), Simdi);
            }

            MalKabulOzeti ozet;
            TaskCompletionSource? bosalma = null;
            lock (_kilit)
            {
                _satirlar[siraNo - 1] = sonuc;
                if (sonuc.HataliMi
                    && sonuc.KutuAnahtari is { } anahtar
                    && _okutulanKutular.TryGetValue(anahtar, out var kayitliSiraNo)
                    && kayitliSiraNo == siraNo)
                {
                    _okutulanKutular.Remove(anahtar);
                }
                _bekleyenSayisi--;
                ozet = OzetHesapla();
                if (_bekleyenSayisi == 0)
                {
                    bosalma = _bosalma;
                    _bosalma = null;
                }
            }

            OlayYayinla(sonuc, ozet);
            bosalma?.TrySetResult();
        }
    }

    private void OlayYayinla(MalKabulSatiri satir, MalKabulOzeti ozet)
    {
        var dinleyiciler = SatirArkaPlandaGuncellendi;
        if (dinleyiciler is null)
        {
            return;
        }

        var bilgi = new MalKabulSatiriOlayBilgisi(satir, ozet);
        foreach (var dinleyici in dinleyiciler.GetInvocationList().Cast<EventHandler<MalKabulSatiriOlayBilgisi>>())
        {
            try
            {
                dinleyici(this, bilgi);
            }
            catch (Exception)
            {
            }
        }
    }

    private MalKabulOzeti OzetHesapla()
    {
        var kabul = 0;
        var hata = 0;
        var bekleyen = 0;
        foreach (var satir in _satirlar)
        {
            switch (satir.Durum)
            {
                case MalKabulSatiriDurumu.KabulEdildi:
                    kabul++;
                    break;
                case MalKabulSatiriDurumu.Hata:
                    hata++;
                    break;
                default:
                    bekleyen++;
                    break;
            }
        }
        return new MalKabulOzeti(_satirlar.Count, kabul, hata, bekleyen);
    }

    private static string HataMesajiOlustur(Exception hata) => hata switch
    {
        StokHatasi stokHatasi => stokHatasi.Message,
        InvalidOperationException or ArgumentException => hata.Message,
        _ => BeklenmeyenHataMesaji
    };
}
