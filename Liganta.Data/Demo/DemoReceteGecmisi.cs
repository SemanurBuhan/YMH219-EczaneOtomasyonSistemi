using Bogus;
using Liganta.Core.DisSistemler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Hastalar;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;

namespace Liganta.Data.Demo;

internal sealed record DemoReceteSatiri(int Sira, int KutuAdedi, string Doz, int SureGun, IlacGrubu? Grup);

internal sealed record DemoReceteTaslagi(ReceteBolumu Bolum, string Hekim, ReceteTuru Tur, IReadOnlyList<DemoReceteSatiri> Satirlar);

internal sealed record DemoReceteSonucu(Recete Recete, IReadOnlyList<Rapor> YeniRaporlar);

internal sealed class DemoReceteGecmisi
{
    public const double ReceteliSatisOrani = 0.5;

    public const string VarsayilanBolum = "Aile hekimliği";

    private const int AyniSinifBekleme = 25;

    private const int HastaDenemeSayisi = 40;

    private const string NumaraKarakterleri = "ABCDEFGHJKLMNPRSTUVYZ0123456789";

    private readonly Randomizer _zar;
    private readonly List<Aday> _adaylar = [];
    private readonly List<Aday> _ilkIlaclar;
    private readonly double _ilkToplam;
    private readonly HashSet<string> _numaralar = new(DemoEReceteleri.Numaralar, StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(Guid HastaId, string TaniKodu), Rapor> _raporlar = [];
    private readonly Dictionary<Guid, KatilimStatusu> _statuler = [];
    private readonly Dictionary<(Guid HastaId, string Sinif), DateOnly> _sonAlimlar = [];
    private int _raporSirasi = 5000;
    private int _provizyonSirasi;

    public DemoReceteGecmisi(IReadOnlyList<(Urun Urun, double Populerlik)> urunler, int tohum, bool cocukVar)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        _zar = new Randomizer(tohum);
        for (var i = 0; i < urunler.Count; i++)
        {
            if (urunler[i].Urun is not Ilac ilac || urunler[i].Populerlik <= 0)
            {
                continue;
            }
            var uretim = new UretimIlaci(ilac.Id, ilac.Ad, ilac.EtkenMadde, ilac.AtcKodu, ilac.ReceteTuru);
            var gruplar = EReceteBolumleri.Tumu
                .Where(b => cocukVar || !b.CocukBolumu)
                .SelectMany(b => b.Gruplar.Where(g => g.Kapsar(uretim)).Select(g => (b, g)))
                .ToList();
            _adaylar.Add(new Aday(i, ilac, urunler[i].Populerlik, EReceteUretici.IlacSinifi(ilac.AtcKodu), gruplar));
        }
        _ilkIlaclar = _adaylar.Where(a => a.Ilac.ReceteGerekir).ToList();
        _ilkToplam = _ilkIlaclar.Sum(a => a.Populerlik);
    }

    public bool UretilebilirMi => _ilkIlaclar.Count > 0;

    public DemoReceteTaslagi TaslakOlustur()
    {
        var ilk = AgirlikliSec(_ilkIlaclar, _ilkToplam);
        var (bolum, grup) = ilk.Gruplar.Count > 0
            ? ilk.Gruplar[_zar.Int(0, ilk.Gruplar.Count - 1)]
            : (EReceteBolumleri.Tumu.First(b => b.Ad == VarsayilanBolum), (IlacGrubu?)null);
        var secilenler = new List<(Aday Ilac, IlacGrubu? Grup)> { (ilk, grup) };
        var hedef = ilk.Ilac.ReceteTuru != ReceteTuru.Normal ? 1 : _zar.Double() switch { < 0.5 => 1, < 0.83 => 2, _ => 3 };
        for (var deneme = 0; grup is not null && secilenler.Count < hedef && deneme < 6; deneme++)
        {
            var sonraki = bolum.Gruplar[_zar.Int(0, bolum.Gruplar.Count - 1)];
            var uyanlar = _adaylar
                .Where(a => a.Ilac.ReceteTuru == ReceteTuru.Normal && a.Gruplar.Any(g => g.Grup == sonraki) && secilenler.All(s => s.Ilac.Sinif != a.Sinif))
                .ToList();
            if (uyanlar.Count > 0)
            {
                secilenler.Add((AgirlikliSec(uyanlar, uyanlar.Sum(a => a.Populerlik)), sonraki));
            }
        }
        var satirlar = secilenler.Select(s =>
        {
            var doz = s.Grup is null ? "1x1" : s.Grup.Dozlar[_zar.Int(0, s.Grup.Dozlar.Count - 1)];
            var kutu = s.Ilac.Ilac.ReceteTuru == ReceteTuru.Normal && s.Ilac.Ilac.SatisFiyati <= DemoStokPlani.SeyrekSatisSiniri && _zar.Bool(0.12f) ? 2 : 1;
            return new DemoReceteSatiri(s.Ilac.Sira, kutu, doz, EReceteUretici.KullanimSuresi(s.Ilac.Ilac.Ad, doz, kutu) ?? 30, s.Grup);
        }).ToList();
        return new DemoReceteTaslagi(bolum, bolum.Hekimler[_zar.Int(0, bolum.Hekimler.Count - 1)], ilk.Ilac.ReceteTuru, satirlar);
    }

    public DemoReceteSonucu ReceteOlustur(DemoReceteTaslagi taslak, IReadOnlyList<Hasta> hastalar, IReadOnlyList<(Ilac Ilac, IReadOnlyList<KarekodKutu> Kutular)> ilaclar, DateOnly gun, DateTime zaman, Guid kullaniciId)
    {
        ArgumentNullException.ThrowIfNull(taslak);
        ArgumentNullException.ThrowIfNull(ilaclar);
        var siniflar = ilaclar.Select(i => EReceteUretici.IlacSinifi(i.Ilac.AtcKodu)).ToList();
        var hasta = HastaSec(taslak, hastalar, siniflar, gun);
        foreach (var sinif in siniflar)
        {
            _sonAlimlar[(hasta.Id, sinif)] = gun;
        }

        var kayit = zaman.AddMinutes(-4);
        var recete = new Recete(YeniNumara(), hasta.Id, taslak.Hekim, taslak.Bolum.Ad, gun, taslak.Tur, StatuBul(hasta, gun), kayit, kullaniciId);
        var yeniRaporlar = new List<Rapor>();
        for (var i = 0; i < taslak.Satirlar.Count; i++)
        {
            var satir = taslak.Satirlar[i];
            var (ilac, kutular) = ilaclar[i];
            Guid? raporId = null;
            if (satir.Grup is { Raporlu: true } grup)
            {
                var anahtar = (hasta.Id, grup.TaniKodu);
                if (!_raporlar.TryGetValue(anahtar, out var rapor))
                {
                    var baslangic = gun.AddDays(-_zar.Int(5, 200));
                    rapor = new Rapor(hasta.Id, $"RP{baslangic.Year}-{_raporSirasi++}", grup.TaniKodu, grup.TaniAdi, baslangic, baslangic.AddYears(1));
                    _raporlar[anahtar] = rapor;
                    yeniRaporlar.Add(rapor);
                }
                raporId = rapor.Id;
            }
            var kalem = recete.KalemEkle(ilac.Ad, ilac.EtkenMadde, ilac.AtcKodu, satir.Doz, satir.KutuAdedi, satir.SureGun, raporId);
            foreach (var kutu in kutular)
            {
                recete.KutuEsle(kalem.Id, ilac.Id, kutu.Id, ilac.Ad, HamKarekod(kutu), ilac.SatisFiyati, kayit.AddMinutes(1));
            }
        }
        var raporlar = _raporlar.Values.Where(r => r.HastaId == hasta.Id).ToList();
        recete.KatilimPayiAta(KatilimPayiHesaplayici.Hesapla(recete, raporlar));
        recete.GidenKutusunaAl(kayit.AddMinutes(2));
        recete.ProvizyonAl($"PRV{gun:yyMMdd}{++_provizyonSirasi:0000}", kayit.AddMinutes(2));
        return new DemoReceteSonucu(recete, yeniRaporlar);
    }

    public static string HamKarekod(KarekodKutu kutu)
    {
        ArgumentNullException.ThrowIfNull(kutu);
        return $"01{kutu.Gtin.Gtin14}17{kutu.SonKullanmaTarihi:yyMMdd}10{kutu.PartiNo}<GS>21{kutu.SeriNo}";
    }

    private Hasta HastaSec(DemoReceteTaslagi taslak, IReadOnlyList<Hasta> hastalar, IReadOnlyList<string> siniflar, DateOnly gun)
    {
        Hasta? uyan = null;
        for (var deneme = 0; deneme < HastaDenemeSayisi; deneme++)
        {
            var hasta = hastalar[_zar.Int(0, hastalar.Count - 1)];
            var uretim = new UretimHastasi(hasta.Id, hasta.AdSoyad, null, hasta.DogumTarihi, EReceteUretici.CinsiyetTahmini(hasta.AdSoyad));
            if (!taslak.Bolum.HastayaUyarMi(uretim, gun) || taslak.Satirlar.Any(s => s.Grup is { } g && !g.HastayaUyarMi(uretim)))
            {
                continue;
            }
            uyan ??= hasta;
            if (siniflar.All(s => !_sonAlimlar.TryGetValue((hasta.Id, s), out var son) || gun.DayNumber - son.DayNumber >= AyniSinifBekleme))
            {
                return hasta;
            }
        }
        return uyan ?? hastalar[_zar.Int(0, hastalar.Count - 1)];
    }

    private KatilimStatusu StatuBul(Hasta hasta, DateOnly gun)
    {
        if (!_statuler.TryGetValue(hasta.Id, out var statu))
        {
            statu = EReceteUretici.Statu(new TohumluZar((ulong)_zar.Int(1, int.MaxValue)), new UretimHastasi(hasta.Id, hasta.AdSoyad, null, hasta.DogumTarihi), gun);
            _statuler[hasta.Id] = statu;
        }
        return statu;
    }

    private string YeniNumara()
    {
        while (true)
        {
            var numara = _zar.String2(EReceteBicimi.Uzunluk, NumaraKarakterleri);
            if (_numaralar.Add(numara))
            {
                return numara;
            }
        }
    }

    private Aday AgirlikliSec(IReadOnlyList<Aday> adaylar, double toplam)
    {
        var kalan = _zar.Double() * toplam;
        foreach (var aday in adaylar)
        {
            kalan -= aday.Populerlik;
            if (kalan < 0)
            {
                return aday;
            }
        }
        return adaylar[^1];
    }

    private sealed record Aday(int Sira, Ilac Ilac, double Populerlik, string Sinif, IReadOnlyList<(ReceteBolumu Bolum, IlacGrubu Grup)> Gruplar);
}
