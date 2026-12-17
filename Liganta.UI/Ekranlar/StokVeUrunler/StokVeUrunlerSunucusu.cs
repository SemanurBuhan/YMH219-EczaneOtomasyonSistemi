using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public sealed class StokVeUrunlerSunucusu
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IStokVeUrunlerGorunumu _gorunum;
    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IStokServisi _stokServisi;
    private readonly TimeProvider _saat;
    private readonly IYetkiDenetleyici _yetki;
    private readonly SemaphoreSlim _veriKilidi;

    private IReadOnlyList<UrunSatiri> _tumSatirlar = [];
    private HashSet<Guid> _kritikUrunler = [];
    private HashSet<Guid> _miadiYaklasanUrunler = [];
    private string _arama = string.Empty;
    private TurFiltresi _tur = TurFiltresi.Tumu;
    private bool _sadeceKritik;
    private bool _sadeceMiadiYaklasan;
    private Guid? _seciliUrunId;
    private CancellationTokenSource? _partiIptal;

    public StokVeUrunlerSunucusu(
        IStokVeUrunlerGorunumu gorunum,
        IUrunRepository urunler,
        IStokRepository stok,
        IStokServisi stokServisi,
        TimeProvider saat,
        IYetkiDenetleyici yetki,
        SemaphoreSlim veriKilidi)
    {
        ArgumentNullException.ThrowIfNull(gorunum);
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(stokServisi);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(veriKilidi);
        _gorunum = gorunum;
        _urunler = urunler;
        _stok = stok;
        _stokServisi = stokServisi;
        _saat = saat;
        _yetki = yetki;
        _veriKilidi = veriKilidi;
    }

    public const string UrunKartiYetkiYokMesaji = "Ürün kartı için yetkiniz yok. Yeni ürün eklemek ya da kartı düzenlemek için eczacıya danışın.";

    public async Task YukleAsync(CancellationToken iptal = default)
    {
        _gorunum.UrunKartiDugmeleriniAyarla(_yetki.YetkisiVarMi(Yetki.UrunKarti), UrunKartiYetkiYokMesaji);
        _gorunum.YukleniyorGoster(true);
        try
        {
            await _veriKilidi.WaitAsync(iptal);
            try
            {
                var urunler = await _urunler.ListeleAsync(true, iptal);
                var miktarlar = await _stok.UrunlerinToplamMiktarlariniGetirAsync(iptal);
                var kritikler = await _stokServisi.KritikStoktakilerAsync(iptal);
                var miadiYaklasanlar = await _stokServisi.MiadiYaklasanlarAsync(PartiSatiri.YaklasanGunSayisi, iptal);

                _tumSatirlar = urunler.Select(u => SatirOlustur(u, miktarlar)).ToList();
                _kritikUrunler = kritikler.Select(k => k.UrunId).ToHashSet();
                _miadiYaklasanUrunler = miadiYaklasanlar.Select(m => m.UrunId).ToHashSet();
            }
            finally
            {
                _veriKilidi.Release();
            }

            iptal.ThrowIfCancellationRequested();
            Filtrele();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!iptal.IsCancellationRequested)
        {
            _gorunum.HataGoster($"Ürün listesi yüklenemedi. Veritabanı bağlantısını kontrol edip ekranı yeniden açın. Ayrıntı: {hata.GetBaseException().Message}");
        }
        finally
        {
            if (!iptal.IsCancellationRequested)
            {
                _gorunum.YukleniyorGoster(false);
            }
        }
    }

    public async Task YeniUrunIstendiAsync(CancellationToken iptal = default) => await UrunKartiIsleAsync(null, iptal);

    public async Task UrunKartiIstendiAsync(UrunSatiri? satir, CancellationToken iptal = default)
    {
        if (satir is null)
        {
            _gorunum.BilgiGoster("Ürün kartını açmak için önce listeden bir ürün seçin.");
            return;
        }
        await UrunKartiIsleAsync(satir.Id, iptal);
    }

    private async Task UrunKartiIsleAsync(Guid? urunId, CancellationToken iptal)
    {
        if (!_yetki.YetkisiVarMi(Yetki.UrunKarti))
        {
            _gorunum.HataGoster(UrunKartiYetkiYokMesaji);
            return;
        }
        var kaydedilen = _gorunum.UrunKartiAc(urunId);
        if (kaydedilen is not { } id)
        {
            return;
        }
        _seciliUrunId = null;
        await YukleAsync(iptal);
        _gorunum.UrunuSec(id);
        var ad = _tumSatirlar.FirstOrDefault(u => u.Id == id)?.Ad ?? "Ürün";
        _gorunum.BilgiGoster($"{ad} kaydedildi.");
    }

    public void AramaDegistir(string? metin)
    {
        _arama = metin?.Trim() ?? string.Empty;
        Filtrele();
    }

    public void TurDegistir(TurFiltresi tur)
    {
        _tur = tur;
        Filtrele();
    }

    public void KritikFiltresiniDegistir(bool acik)
    {
        _sadeceKritik = acik;
        Filtrele();
    }

    public void MiadiYaklasanFiltresiniDegistir(bool acik)
    {
        _sadeceMiadiYaklasan = acik;
        Filtrele();
    }

    public async Task UrunSecildiAsync(UrunSatiri? satir, CancellationToken iptal = default)
    {
        _partiIptal?.Cancel();
        _partiIptal?.Dispose();
        _partiIptal = null;

        if (satir is null)
        {
            _seciliUrunId = null;
            _gorunum.PartiPaneliniTemizle();
            return;
        }
        if (_seciliUrunId == satir.Id)
        {
            return;
        }
        _seciliUrunId = satir.Id;

        var kaynak = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        _partiIptal = kaynak;
        var jeton = kaynak.Token;
        try
        {
            await _veriKilidi.WaitAsync(jeton);
            IReadOnlyList<Core.Stok.StokPartisi> partiler;
            try
            {
                partiler = await _stok.UrununPartileriniGetirAsync(satir.Id, true, jeton);
            }
            finally
            {
                _veriKilidi.Release();
            }

            jeton.ThrowIfCancellationRequested();
            var bugun = DateOnly.FromDateTime(_saat.GetLocalNow().DateTime);
            _gorunum.PartileriGoster(satir.Ad, partiler.Select(p => PartiSatiri.Olustur(p, bugun)).ToList());
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception hata) when (!jeton.IsCancellationRequested)
        {
            _gorunum.HataGoster($"Partiler yüklenemedi. Ayrıntı: {hata.GetBaseException().Message}");
        }
    }

    public static IReadOnlyList<UrunSatiri> Filtrele(
        IEnumerable<UrunSatiri> satirlar,
        string arama,
        TurFiltresi tur,
        ISet<Guid>? sadeceBunlar)
    {
        ArgumentNullException.ThrowIfNull(satirlar);
        var sorgu = satirlar;

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var aranan = arama.Trim();
            sorgu = sorgu.Where(s =>
                Turkce.CompareInfo.IndexOf(s.Ad, aranan, CompareOptions.IgnoreCase) >= 0 ||
                s.Barkod.Contains(aranan, StringComparison.Ordinal));
        }
        if (tur == TurFiltresi.Ilac)
        {
            sorgu = sorgu.Where(s => s.Tur == IlacTuru);
        }
        else if (tur == TurFiltresi.IlacDisi)
        {
            sorgu = sorgu.Where(s => s.Tur != IlacTuru);
        }
        if (sadeceBunlar is not null)
        {
            sorgu = sorgu.Where(s => sadeceBunlar.Contains(s.Id));
        }
        return sorgu.ToList();
    }

    public const string IlacTuru = "İlaç";

    public const string IlacDisiTuru = "İlaç dışı";

    private void Filtrele()
    {
        HashSet<Guid>? kisit = null;
        if (_sadeceKritik)
        {
            kisit = [.. _kritikUrunler];
        }
        if (_sadeceMiadiYaklasan)
        {
            kisit = kisit is null ? [.. _miadiYaklasanUrunler] : [.. kisit.Intersect(_miadiYaklasanUrunler)];
        }
        _gorunum.SatirlariGoster(Filtrele(_tumSatirlar, _arama, _tur, kisit), _tumSatirlar.Count);
    }

    private static UrunSatiri SatirOlustur(Urun urun, IReadOnlyDictionary<Guid, int> miktarlar)
    {
        var toplam = miktarlar.TryGetValue(urun.Id, out var miktar) ? miktar : 0;
        return new UrunSatiri(
            urun.Id,
            urun.Ad,
            urun.Barkod.Deger,
            urun is Ilac ? IlacTuru : IlacDisiTuru,
            urun.SatisFiyati,
            urun.KdvOrani,
            toplam,
            urun.KritikStokSeviyesi,
            UrunSatiri.DurumBelirle(toplam, urun.KritikStokSeviyesi));
    }
}
