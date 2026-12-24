using System.Globalization;
using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Receteler;
using Liganta.Core.Zaman;

namespace Liganta.Core.DisSistemler;

public sealed class MedulaSimulatoru : IMedulaServisi
{
    public const string VarsayilanSistemAdi = "MEDULA";

    public const string RetNedeni = "hastanın SGK müstehaklığı doğrulanamadı (provizyon verilmedi)";

    private readonly ISimulatorAyarlari _ayarlar;
    private readonly TimeProvider _saat;
    private readonly Lock _kilit = new();
    private readonly Dictionary<Guid, string> _islemler = [];
    private readonly Dictionary<string, Guid> _karsilananlar = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, EReceteBilgisi> _uretilenler = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IReadOnlyList<string>> _birlikteUretilenler = new(StringComparer.OrdinalIgnoreCase);
    private readonly EReceteUretici? _uretici;
    private int _provizyonSirasi;

    public MedulaSimulatoru(ISimulatorAyarlari ayarlar, TimeProvider saat)
        : this(ayarlar, saat, null)
    {
    }

    public MedulaSimulatoru(ISimulatorAyarlari ayarlar, TimeProvider saat, EReceteUretici? uretici)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(saat);
        _ayarlar = ayarlar;
        _saat = saat;
        _uretici = uretici;
    }

    public string SistemAdi => VarsayilanSistemAdi;

    public int KaydedilenReceteSayisi
    {
        get
        {
            lock (_kilit)
            {
                return _karsilananlar.Count;
            }
        }
    }

    public async Task<MedulaSonucu> EReceteSorgulaAsync(string eReceteNo, CancellationToken iptal = default)
    {
        var durum = await BekleAsync(iptal);
        if (durum == SimulatorDurumu.Ret)
        {
            return MedulaSonucu.Reddedildi(RetNedeni);
        }
        if (!EReceteBicimi.UyarMi(eReceteNo, out var no))
        {
            return MedulaSonucu.Reddedildi($"{EReceteBicimi.Aciklama} Numarayı hastanın telefonundaki SMS'ten kontrol edin.");
        }
        var bilgi = await BulAsync(no, iptal);
        if (bilgi is null)
        {
            return MedulaSonucu.Reddedildi($"{no} numaralı e-reçete bulunamadı. Numarayı hastanın telefonundaki SMS'ten kontrol edin.");
        }
        lock (_kilit)
        {
            if (_karsilananlar.ContainsKey(bilgi.EReceteNo))
            {
                return MedulaSonucu.Reddedildi($"{bilgi.EReceteNo} numaralı e-reçete daha önce karşılanmış.");
            }
        }
        return MedulaSonucu.Sorgulandi(bilgi);
    }

    public async Task<MedulaSonucu> HastaninEReceteleriniSorgulaAsync(string hastaAdSoyad, string? tcKimlikNo, string acikEReceteNo, CancellationToken iptal = default)
    {
        var durum = await BekleAsync(iptal);
        if (durum == SimulatorDurumu.Ret)
        {
            return MedulaSonucu.Reddedildi(RetNedeni);
        }
        if (!EReceteBicimi.UyarMi(acikEReceteNo, out var acik))
        {
            return MedulaSonucu.HastaReceteleri([]);
        }
        lock (_kilit)
        {
            IReadOnlyList<string> numaralar = DemoEReceteleri.Numaralar.Contains(acik, StringComparer.OrdinalIgnoreCase)
                ? DemoEReceteleri.HastaninNumaralari(hastaAdSoyad)
                : _birlikteUretilenler.TryGetValue(acik, out var grup) ? grup : [];
            return MedulaSonucu.HastaReceteleri(numaralar.Where(n => !_karsilananlar.ContainsKey(n)).ToList());
        }
    }

    public async Task<MedulaSonucu> ReceteKaydetAsync(MedulaReceteIstegi istek, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        var durum = await BekleAsync(iptal);
        if (durum == SimulatorDurumu.Ret)
        {
            return MedulaSonucu.Reddedildi(RetNedeni);
        }
        lock (_kilit)
        {
            if (_islemler.TryGetValue(istek.IslemAnahtari, out var oncekiProvizyon))
            {
                return MedulaSonucu.Onaylandi(istek.EReceteNo, oncekiProvizyon);
            }
            if (_karsilananlar.TryGetValue(istek.EReceteNo, out var baskaIslem) && baskaIslem != istek.IslemAnahtari)
            {
                return MedulaSonucu.Reddedildi($"{istek.EReceteNo} numaralı e-reçete daha önce karşılanmış.");
            }
            if (istek.Kutular.Count == 0)
            {
                return MedulaSonucu.Reddedildi("reçetede okutulmuş kutu yok.");
            }
            _provizyonSirasi++;
            var provizyon = $"PRV{TurkiyeSaati.Bugun(_saat):yyMMdd}{_provizyonSirasi.ToString("0000", CultureInfo.InvariantCulture)}";
            _islemler[istek.IslemAnahtari] = provizyon;
            _karsilananlar[istek.EReceteNo] = istek.IslemAnahtari;
            return MedulaSonucu.Onaylandi(istek.EReceteNo, provizyon);
        }
    }

    public void BellegiSifirla()
    {
        lock (_kilit)
        {
            _islemler.Clear();
            _karsilananlar.Clear();
            _uretilenler.Clear();
            _birlikteUretilenler.Clear();
        }
    }

    public bool UretildiMi(string eReceteNo)
    {
        lock (_kilit)
        {
            return _uretilenler.ContainsKey((eReceteNo ?? string.Empty).Trim());
        }
    }

    private async Task<EReceteBilgisi?> BulAsync(string no, CancellationToken iptal)
    {
        var bugun = TurkiyeSaati.Bugun(_saat);
        if (DemoEReceteleri.Bul(no, bugun) is { } sabit)
        {
            return sabit;
        }
        lock (_kilit)
        {
            if (_uretilenler.TryGetValue(no, out var onceki))
            {
                return onceki;
            }
        }
        if (_uretici is null)
        {
            return null;
        }
        var uretilen = await _uretici.UretAsync(no, bugun, _ayarlar.SiradakiReceteSenaryosu, iptal);
        if (uretilen is null)
        {
            return null;
        }
        lock (_kilit)
        {
            var grup = uretilen.Tumu.Select(b => b.EReceteNo).ToList();
            foreach (var bilgi in uretilen.Tumu)
            {
                if (_uretilenler.TryAdd(bilgi.EReceteNo, bilgi))
                {
                    _birlikteUretilenler[bilgi.EReceteNo] = grup;
                }
            }
            return _uretilenler[no];
        }
    }

    private async Task<SimulatorDurumu> BekleAsync(CancellationToken iptal)
    {
        var durum = _ayarlar.DurumGetir(DisSistemTuru.Medula);
        if (durum == SimulatorDurumu.Kilitlenme)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, _saat, iptal);
        }
        var gecikme = _ayarlar.YanitGecikmesi;
        if (gecikme > TimeSpan.Zero)
        {
            await Task.Delay(gecikme, _saat, iptal);
        }
        if (durum == SimulatorDurumu.Cokus)
        {
            throw new MedulaBaglantiHatasi($"{SistemAdi} bağlantısı koptu.");
        }
        return durum;
    }
}
