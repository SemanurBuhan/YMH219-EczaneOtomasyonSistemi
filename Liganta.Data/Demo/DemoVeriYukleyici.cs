using Bogus;
using Liganta.Core.Arayuzler;
using Liganta.Core.Cariler;
using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Eczane;
using Liganta.Core.Hastalar;
using Liganta.Core.Its;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Liganta.Core.Stok;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.Data.Isler;
using Liganta.Data.Its;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Demo;

public sealed class DemoVeriYukleyici
{
    public const int Tohum = 20261216;

    public const int KucukGecmisGunSayisi = 7;

    private const int KucukSecimAraligi = 20;

    private const decimal VeresiyeEnAz = 120m;

    private const decimal VeresiyeEnCok = 660m;

    private const string BarkodOneki = "869";

    private const string PartiKarakterleri = "ABCDEFGHJKLMNPRSTUVYZ0123456789";

    private const string SeriKarakterleri = "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789";

    private const string GirisAciklamasi = "Demo veri girişi";

    public const string SifirlamaAciklamasi = "Demo verisi sıfırlandı";

    public const string OrnekVeriAciklamasi = "İlk açılışta örnek veriler yüklendi";

    public const string KurulumYapilmisMesaji = "Bu bilgisayarda kurulum yapılmış. Örnek veriler yalnızca ilk açılışta yüklenir; sonradan Ayarlar > Demo paneli kullanılır.";

    public const DenetimIslemi SifirlamaDenetimIslemi = DenetimIslemi.DemoVerisiSifirlandi;

    public static readonly IReadOnlyList<DemoHesabi> DemoHesaplari =
    [
        new("eczaci", "Yakup Buhan", Rol.Eczaci, "Eczaci2026"),
        new("kalfa", "Oğuzhan Dereköylü", Rol.Kalfa, "Kalfa2026"),
        new("muhasebeci", "Sevgül Ilgaztepe", Rol.Muhasebeci, "Muhasebe2026")
    ];

    public static readonly DemoEczaneTanimi DemoEczane = new("Kapitol Eczanesi", "Diyarbakır", "Bismil");

    private readonly HashSet<string> _kullanilanBarkodlar = [];

    private readonly HashSet<string> _kullanilanSeriNolar = [];

    private readonly HashSet<(Guid, string)> _kullanilanPartiNolar = [];

    private readonly List<KarekodKutu> _kutular = [];

    private List<HazirSatis>? _satisPlani;

    private DemoReceteGecmisi? _receteGecmisi;

    private readonly List<(CariHesap Hesap, int SatisSayisi)> _veresiyeliler = [];

    private readonly IParolaOzetleyici _parolaOzetleyici;

    private readonly DemoVeriBoyutu _boyut;

    private Randomizer _rastgele = new(Tohum);

    public DemoVeriYukleyici()
        : this(new Pbkdf2ParolaOzetleyici())
    {
    }

    public DemoVeriYukleyici(IParolaOzetleyici parolaOzetleyici, DemoVeriBoyutu boyut = DemoVeriBoyutu.Tam)
    {
        ArgumentNullException.ThrowIfNull(parolaOzetleyici);
        _parolaOzetleyici = parolaOzetleyici;
        _boyut = boyut;
    }

    public async Task<bool> YukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default, IProgress<string>? ilerleme = null)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        var otomatik = baglam.ChangeTracker.AutoDetectChangesEnabled;
        baglam.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            ilerleme?.Report(IlerlemeUrunler);
            var urunlerEklendi = await UrunleriYukleAsync(baglam, simdi, iptal);
            ilerleme?.Report(IlerlemeKisiler);
            var kullanicilarEklendi = await KullanicilariYukleAsync(baglam, simdi, iptal);
            await KarekodListeleriniYukleAsync(baglam, simdi, iptal);
            var eczaneEklendi = await EczaneyiYukleAsync(baglam, simdi, iptal);
            var hastalarEklendi = await HastalariYukleAsync(baglam, simdi, iptal);
            var kurallarEklendi = await KurallariYukleAsync(baglam, simdi, iptal);
            var kesintilerEklendi = await KesintileriYukleAsync(baglam, simdi, iptal);
            ilerleme?.Report(IlerlemeSatislar);
            var satislarEklendi = await SatisGecmisiniYukleAsync(baglam, iptal);
            await TabloIstatistikleri.YenileAsync(baglam, iptal);
            return urunlerEklendi || kullanicilarEklendi || eczaneEklendi || hastalarEklendi || kurallarEklendi || kesintilerEklendi || satislarEklendi;
        }
        finally
        {
            baglam.ChangeTracker.AutoDetectChangesEnabled = otomatik;
        }
    }

    public const string IlerlemeSilme = "Eski kayıtlar siliniyor";

    public const string IlerlemeUrunler = "1.200 ürün, stok partileri ve karekodlu kutular yükleniyor";

    public const string IlerlemeKisiler = "Kullanıcılar, hastalar ve SUT kuralları yükleniyor";

    public const string IlerlemeSatislar = "90 günlük satış geçmişi yükleniyor";

    public Task SifirlaAsync(LigantaDbContext baglam, DateTime simdi, string? sifirlayanKullaniciAdi, CancellationToken iptal = default, IProgress<string>? ilerleme = null) =>
        SilipYukleAsync(baglam, simdi, sifirlayanKullaniciAdi, SifirlamaAciklamasi, false, iptal, ilerleme);

    public Task OrnekVerilerleBaslatAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default, IProgress<string>? ilerleme = null) =>
        SilipYukleAsync(baglam, simdi, null, OrnekVeriAciklamasi, true, iptal, ilerleme);

    private async Task SilipYukleAsync(LigantaDbContext baglam, DateTime simdi, string? sifirlayanKullaniciAdi, string aciklama, bool yalnizcaBosken, CancellationToken iptal, IProgress<string>? ilerleme)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        await using var islem = await baglam.Database.BeginTransactionAsync(iptal);
        if (baglam.Database.IsNpgsql())
        {
            await PostgreSqlSiraliIslem.VeriKilidiniTekBasinaAlAsync(baglam, iptal);
        }

        if (yalnizcaBosken && await baglam.Kullanicilar.AnyAsync(iptal))
        {
            throw new InvalidOperationException(KurulumYapilmisMesaji);
        }

        ilerleme?.Report(IlerlemeSilme);
        await TumVeriyiSilAsync(baglam, iptal);
        baglam.ChangeTracker.Clear();

        await YukleAsync(baglam, simdi, iptal, ilerleme);

        var kullaniciAdi = Kullanici.KullaniciAdiNormallestir(sifirlayanKullaniciAdi ?? string.Empty);
        var sifirlayan = kullaniciAdi.Length == 0
            ? null
            : await baglam.Kullanicilar.FirstOrDefaultAsync(k => k.KullaniciAdi == kullaniciAdi, iptal);

        baglam.DenetimKayitlari.Add(new DenetimKaydi(
            simdi,
            SifirlamaDenetimIslemi,
            sifirlayan?.Id,
            sifirlayan?.KullaniciAdi ?? (kullaniciAdi.Length == 0 ? null : kullaniciAdi),
            aciklama));
        await baglam.SaveChangesAsync(iptal);

        await islem.CommitAsync(iptal);
        baglam.ChangeTracker.Clear();
    }

    public async Task<bool> SatisGecmisiniYukleAsync(LigantaDbContext baglam, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        var plan = _satisPlani;
        var receteler = _receteGecmisi;
        _satisPlani = null;
        _receteGecmisi = null;
        if (plan is null || plan.Count == 0 || await baglam.Satislar.AnyAsync(iptal))
        {
            return false;
        }
        var kullanicilar = await baglam.Kullanicilar.Where(k => k.Rol == Rol.Eczaci || k.Rol == Rol.Kalfa).OrderBy(k => k.OlusturmaTarihi).ToListAsync(iptal);
        var eczaci = kullanicilar.FirstOrDefault(k => k.Rol == Rol.Eczaci);
        var kalfa = kullanicilar.FirstOrDefault(k => k.Rol == Rol.Kalfa) ?? eczaci;
        if (eczaci is null || kalfa is null)
        {
            return false;
        }
        var senaryoHastalari = SenaryoHastalari.Select(h => h.AdSoyad).ToList();
        var receteHastalari = await baglam.Hastalar.Where(h => !senaryoHastalari.Contains(h.AdSoyad)).OrderBy(h => h.AdSoyad).ToListAsync(iptal);
        var veresiyeSatislari = VeresiyeSatislariniSec(plan);
        var satislar = new List<Satis>(plan.Count);
        foreach (var hazir in plan)
        {
            var kullaniciId = hazir.Plan.Eczaci ? eczaci.Id : kalfa.Id;
            satislar.Add(hazir.Plan.Recete is { } taslak && receteler is not null
                ? ReceteliSatisEkle(baglam, hazir, taslak, receteler, receteHastalari, kullaniciId)
                : PerakendeSatisEkle(baglam, hazir, veresiyeSatislari.GetValueOrDefault(hazir), kullaniciId));
        }
        baglam.KasaOturumlari.AddRange(DemoKasaGecmisi.Olustur(satislar, eczaci.Id));
        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    private static Satis PerakendeSatisEkle(LigantaDbContext baglam, HazirSatis hazir, CariHesap? hesap, Guid kullaniciId)
    {
        var satisNo = SatisServisi.SatisNumarasi(hazir.Plan.Gun, hazir.Plan.Sira);
        var zaman = hazir.Plan.Zaman;
        var satis = new Satis(satisNo, zaman, kullaniciId, hesap?.HastaId);
        foreach (var (urun, parti, miktar) in hazir.Kalemler)
        {
            satis.KalemEkle(urun.Id, urun.Ad, miktar, urun.SatisFiyati, urun.KdvOrani, islemZamani: zaman);
            baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.Satis, miktar, zaman, $"Satış {satisNo}"));
        }
        var odemeZamani = zaman.AddSeconds(40);
        if (hesap is not null)
        {
            satis.OdemeEkle(OdemeTipi.Veresiye, satis.Toplam, odemeZamani);
            satis.Tamamla(odemeZamani);
            baglam.Satislar.Add(satis);
            baglam.CariHareketler.Add(hesap.HareketEkle(CariHareketTuru.VeresiyeSatis, satis.Toplam, odemeZamani, satis.KullaniciId, $"Satış {satisNo}", satis.Id));
            baglam.Entry(hesap).State = EntityState.Modified;
            return satis;
        }
        KalaniOde(satis, hazir.Plan, odemeZamani);
        baglam.Satislar.Add(satis);
        return satis;
    }

    private Satis ReceteliSatisEkle(LigantaDbContext baglam, HazirSatis hazir, DemoReceteTaslagi taslak, DemoReceteGecmisi receteler, IReadOnlyList<Hasta> hastalar, Guid kullaniciId)
    {
        var satisNo = SatisServisi.SatisNumarasi(hazir.Plan.Gun, hazir.Plan.Sira);
        var zaman = hazir.Plan.Zaman;
        var odemeZamani = zaman.AddSeconds(40);
        var ilaclar = hazir.Kalemler
            .Select(k => (Ilac: (Ilac)k.Urun, k.Parti, Kutular: SatilanKutulariEkle(baglam, k.Urun, k.Parti, k.Miktar, odemeZamani)))
            .ToList();
        var (recete, raporlar) = receteler.ReceteOlustur(taslak, hastalar, ilaclar.Select(i => (i.Ilac, i.Kutular)).ToList(), hazir.Plan.Gun, zaman, kullaniciId);
        var satis = new Satis(satisNo, zaman, kullaniciId, recete.HastaId, recete.Id);
        foreach (var (ilac, parti, kutular) in ilaclar)
        {
            foreach (var kutu in kutular)
            {
                var kalem = satis.KalemEkle(ilac.Id, ilac.Ad, 1, ilac.SatisFiyati, ilac.KdvOrani, kutu.Id, islemZamani: zaman);
                satis.KutuAyriminiIsaretle(kalem.Id, true, zaman);
                baglam.StokHareketleri.Add(new StokHareketi(ilac.Id, parti.Id, StokHareketTuru.Satis, 1, odemeZamani, $"Satış {satisNo}, karekod"));
            }
        }
        if (recete.KurumPayi > 0)
        {
            satis.OdemeEkle(OdemeTipi.Kurum, recete.KurumPayi, zaman);
        }
        if (satis.KalanTutar > 0)
        {
            KalaniOde(satis, hazir.Plan, odemeZamani);
        }
        else
        {
            satis.Tamamla(odemeZamani);
        }
        recete.SatisaBagla(satis.Id, odemeZamani);
        baglam.Raporlar.AddRange(raporlar);
        baglam.Satislar.Add(satis);
        baglam.Receteler.Add(recete);
        return satis;
    }

    private static void KalaniOde(Satis satis, PlanliSatis plan, DateTime zaman)
    {
        satis.OdemeEkle(plan.Kart ? OdemeTipi.Kart : OdemeTipi.Nakit, satis.KalanTutar, zaman, plan.Kart ? $"D{plan.Gun:yyMMdd}{plan.Sira:0000}" : null);
        satis.Tamamla(zaman);
    }

    private IReadOnlyList<KarekodKutu> SatilanKutulariEkle(LigantaDbContext baglam, Urun urun, StokPartisi parti, int miktar, DateTime zaman)
    {
        var gtin = new Barkod(urun.Barkod.Gtin14);
        var kutular = new List<KarekodKutu>(miktar);
        for (var i = 0; i < miktar; i++)
        {
            var kutu = new KarekodKutu(gtin, YeniSeriNo(), parti.PartiNo, parti.SonKullanmaTarihi, parti.Id);
            kutu.SatisaCik(zaman);
            baglam.KarekodKutulari.Add(kutu);
            ItsKaydiEkle(baglam, kutu, kutu.SeriNo, ItsKutuDurumu.Satildi);
            kutular.Add(kutu);
        }
        return kutular;
    }

    private Dictionary<HazirSatis, CariHesap> VeresiyeSatislariniSec(IReadOnlyList<HazirSatis> plan)
    {
        var adaylar = plan
            .Where(s => s.Plan.Recete is null && s.Kalemler.Sum(k => k.Urun.SatisFiyati * k.Miktar) is >= VeresiyeEnAz and <= VeresiyeEnCok)
            .TakeLast(plan.Count / 2)
            .ToList();
        var sahipler = _veresiyeliler.SelectMany(v => Enumerable.Repeat(v.Hesap, v.SatisSayisi)).ToList();
        _veresiyeliler.Clear();
        var secilenler = new Dictionary<HazirSatis, CariHesap>(ReferenceEqualityComparer.Instance);
        if (sahipler.Count == 0)
        {
            return secilenler;
        }
        var aralik = adaylar.Count / sahipler.Count;
        for (var i = 0; aralik > 0 && i < sahipler.Count; i++)
        {
            secilenler.Add(adaylar[i * aralik], sahipler[(i * 7) % sahipler.Count]);
        }
        return secilenler;
    }

    private static async Task TumVeriyiSilAsync(LigantaDbContext baglam, CancellationToken iptal)
    {
        if (baglam.Database.IsNpgsql())
        {
            var tablolar = baglam.Model.GetEntityTypes()
                .Select(t => (Ad: t.GetTableName(), Sema: t.GetSchema()))
                .Where(t => t.Ad is not null)
                .Select(t => t.Sema is null ? $"\"{t.Ad}\"" : $"\"{t.Sema}\".\"{t.Ad}\"")
                .Distinct()
                .ToList();
            if (tablolar.Count > 0)
            {
#pragma warning disable EF1002
                await baglam.Database.ExecuteSqlRawAsync($"TRUNCATE TABLE {string.Join(", ", tablolar)} RESTART IDENTITY CASCADE", iptal);
#pragma warning restore EF1002
            }
            return;
        }

        await baglam.Deaktivasyonlar.ExecuteDeleteAsync(iptal);
        await baglam.BozukKarekodlar.ExecuteDeleteAsync(iptal);
        await baglam.ItsBildirimleri.ExecuteDeleteAsync(iptal);
        await baglam.ItsKarsilastirmalari.ExecuteDeleteAsync(iptal);
        await baglam.ItsSimulatorKutulari.ExecuteDeleteAsync(iptal);
        await baglam.KesintiKayitlari.ExecuteDeleteAsync(iptal);
        await baglam.SutDuyurulari.ExecuteDeleteAsync(iptal);
        await baglam.GidenMesajlar.ExecuteDeleteAsync(iptal);
        await baglam.EslenenKutular.ExecuteDeleteAsync(iptal);
        await baglam.ReceteKalemleri.ExecuteDeleteAsync(iptal);
        await baglam.Receteler.ExecuteDeleteAsync(iptal);
        await baglam.Raporlar.ExecuteDeleteAsync(iptal);
        await baglam.SutKurallari.ExecuteDeleteAsync(iptal);
        await baglam.CariHareketler.ExecuteDeleteAsync(iptal);
        await baglam.KasaHareketleri.ExecuteDeleteAsync(iptal);
        await baglam.KasaOturumlari.ExecuteDeleteAsync(iptal);
        await baglam.CariHesaplar.ExecuteDeleteAsync(iptal);
        await baglam.Odemeler.ExecuteDeleteAsync(iptal);
        await baglam.SatisKalemleri.ExecuteDeleteAsync(iptal);
        await baglam.Satislar.ExecuteDeleteAsync(iptal);
        await baglam.KronikIlaclar.ExecuteDeleteAsync(iptal);
        await baglam.Hastalar.ExecuteDeleteAsync(iptal);
        await baglam.StokHareketleri.ExecuteDeleteAsync(iptal);
        await baglam.KarekodKutulari.ExecuteDeleteAsync(iptal);
        await baglam.StokPartileri.ExecuteDeleteAsync(iptal);
        await baglam.Urunler.ExecuteDeleteAsync(iptal);
        await baglam.DenetimKayitlari.ExecuteDeleteAsync(iptal);
        await baglam.Kullanicilar.ExecuteDeleteAsync(iptal);
        await baglam.EczaneBilgileri.ExecuteDeleteAsync(iptal);
    }

    private static readonly IReadOnlyList<DemoHastaTanimi> SenaryoHastalari =
    [
        new("Mehmet Kaya", "5321234567", 1959, true, [new("Ator 20 mg 30 film tablet", -30, 30, 42), new("Glifor 1000 mg 100 film tablet", -28, 30, 42)]),
        new("Fatma Şahin", "5332345678", 1964, false, [new("Coversyl 5 mg 30 film tablet", -20, 30, null)], 2),
        new("Ali Demir", "5343456789", 1971, true, [new("Euthyrox 100 mcg 50 tablet", -27, 30, 4)]),
        new("Zeynep Arslan", "5354567890", 1980, false, [new("Lantus Solostar 100 U/ml 3 ml'lik kartuş içeren enjeksiyon kalemi", -5, 30, null)]),
        new("Hasan Çelik", "5365678901", 1948, false, [], 1),
        new("Elif Yıldırım", "5376789012", 1992, false, [new("Diamicron MR 60 mg 30 tablet", -35, 30, null)])
    ];

    private static readonly IReadOnlyList<DemoHastaTanimi> DemoHastalar = [.. SenaryoHastalari, .. DemoHastaListesi.Hastalar];

    public async Task<bool> HastalariYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.Hastalar.AnyAsync(iptal))
        {
            return false;
        }

        _veresiyeliler.Clear();
        var bugun = TurkiyeSaati.Gun(simdi);
        foreach (var tanim in DemoHastalar)
        {
            var hasta = new Hasta(tanim.AdSoyad, null, TelefonNumarasi.Olustur(tanim.Telefon), new DateOnly(tanim.DogumYili, 3, 15), simdi.AddDays(-60));
            if (tanim.SmsIzni)
            {
                hasta.KvkkRizasiAl(simdi.AddDays(-45));
                hasta.SmsIzniDegistir(true);
            }
            baglam.Hastalar.Add(hasta);
            if (tanim.VeresiyeSatisi is { } veresiyeSatisi)
            {
                var hesap = CariHesap.HastaIcin(hasta.Id, simdi.AddDays(-60));
                baglam.CariHesaplar.Add(hesap);
                _veresiyeliler.Add((hesap, veresiyeSatisi));
            }
            foreach (var ilac in tanim.Ilaclar)
            {
                var rapor = ilac.RaporGun is { } gun ? bugun.AddDays(gun) : (DateOnly?)null;
                baglam.KronikIlaclar.Add(new KronikIlac(hasta.Id, ilac.Ad, null, bugun.AddDays(ilac.AlimGunFarki), ilac.SureGun, rapor, bugun));
            }
        }
        if (_boyut == DemoVeriBoyutu.Tam)
        {
            baglam.Hastalar.AddRange(DemoHastaListesi.ReceteHastalari(new Randomizer(Tohum), bugun, simdi));
        }
        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    public async Task<bool> KurallariYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.SutKurallari.AnyAsync(iptal))
        {
            return false;
        }

        var yilBasi = new DateOnly(TurkiyeSaati.Gun(simdi).Year, 1, 1);
        baglam.SutKurallari.AddRange(RiskliGrupKurallari.Olustur(yilBasi, simdi));
        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    public const string DemoKesintiGerekcesi = "Kan şekeri ölçüm stribi miktarı rapordaki günlük ölçüm sayısını aşıyor";

    public async Task<bool> KesintileriYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.KesintiKayitlari.AnyAsync(iptal))
        {
            return false;
        }
        var eczaci = await baglam.Kullanicilar.Where(k => k.Rol == Rol.Eczaci).OrderBy(k => k.OlusturmaTarihi).FirstOrDefaultAsync(iptal);
        var strip = await baglam.SutKurallari.Where(k => k.Kod == "STRIP-MIKTAR").OrderBy(k => k.GecerlilikBaslangic).FirstOrDefaultAsync(iptal);
        if (eczaci is null || strip is null)
        {
            return false;
        }
        var gecenAy = new DateOnly(TurkiyeSaati.Gun(simdi).Year, TurkiyeSaati.Gun(simdi).Month, 1).AddMonths(-1);
        baglam.KesintiKayitlari.AddRange(
            new KesintiKaydi(null, gecenAy.AddDays(7), 186.40m, DemoKesintiGerekcesi, strip.Id, simdi, eczaci.Id),
            new KesintiKaydi(null, gecenAy.AddDays(20), 142.75m, DemoKesintiGerekcesi + " (ikinci reçete)", strip.Id, simdi, eczaci.Id));
        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    public async Task<bool> EczaneyiYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.EczaneBilgileri.AnyAsync(iptal))
        {
            return false;
        }

        baglam.EczaneBilgileri.Add(new EczaneBilgisi(DemoEczane.Ad, DemoEczane.Il, DemoEczane.Ilce, simdi));
        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    public async Task<bool> UrunleriYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.Urunler.AnyAsync(iptal))
        {
            return false;
        }

        _rastgele = new Randomizer(Tohum);
        _kullanilanBarkodlar.Clear();
        _kullanilanSeriNolar.Clear();
        _kullanilanPartiNolar.Clear();
        _kutular.Clear();

        Doldur(baglam, simdi);
        ItsKayitlariniEkle(baglam);
        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    public async Task<bool> KullanicilariYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.Kullanicilar.AnyAsync(iptal))
        {
            return false;
        }

        foreach (var hesap in DemoHesaplari)
        {
            if (!ParolaKurali.UygunMu(hesap.Parola))
            {
                throw new InvalidOperationException($"{hesap.KullaniciAdi} demo hesabının parolası parola kuralına uymuyor.");
            }
            var parolaOzeti = _parolaOzetleyici.Ozetle(hesap.Parola);
            baglam.Kullanicilar.Add(new Kullanici(hesap.KullaniciAdi, hesap.AdSoyad, hesap.Rol, parolaOzeti, simdi));
        }

        await baglam.SaveChangesAsync(iptal);
        return true;
    }

    private void Doldur(LigantaDbContext baglam, DateTime simdi)
    {
        var bugun = TurkiyeSaati.Gun(simdi);
        var urunler = new List<(Urun Urun, double Populerlik)>();
        foreach (var tanim in SecilenIlaclar())
        {
            var ilac = new Ilac(tanim.Ad, new Barkod(tanim.Barkod), tanim.Fiyat, 10, 2, tanim.EtkenMadde, tanim.ReceteTuru, tanim.AtcKodu, tanim.Receteli);
            urunler.Add((ilac, DemoStokPlani.Populerlik(tanim)));
        }
        foreach (var tanim in SecilenIlacDisiUrunler())
        {
            var urun = new IlacDisiUrun(tanim.Ad, new Barkod(tanim.Barkod), tanim.Fiyat, tanim.KdvOrani, 2, tanim.Kategori, tanim.Marka);
            urunler.Add((urun, DemoStokPlani.Populerlik(tanim)));
        }
        foreach (var (urun, _) in urunler)
        {
            _kullanilanBarkodlar.Add(urun.Barkod.Deger);
        }

        var receteler = new DemoReceteGecmisi(urunler, Tohum, _boyut == DemoVeriBoyutu.Tam);
        var perakendeler = Enumerable.Range(0, urunler.Count).Where(i => !urunler[i].Urun.ReceteGerekir && urunler[i].Populerlik > 0).ToList();
        var birikimli = new double[perakendeler.Count];
        var toplam = 0.0;
        for (var i = 0; i < perakendeler.Count; i++)
        {
            toplam += urunler[perakendeler[i]].Populerlik;
            birikimli[i] = toplam;
        }

        var satislar = new List<PlanliSatis>();
        var satilan = new int[urunler.Count];
        for (var gun = bugun.AddDays(-GecmisGunSayisi); gun < bugun; gun = gun.AddDays(1))
        {
            var adet = DemoStokPlani.GunlukSatisSayisi(gun, _rastgele);
            var zamanlar = Enumerable.Range(0, adet).Select(_ => DemoStokPlani.SatisSaati(_rastgele)).Order().ToList();
            for (var sira = 0; sira < adet; sira++)
            {
                var recete = receteler.UretilebilirMi && _rastgele.Bool((float)DemoReceteGecmisi.ReceteliSatisOrani) ? receteler.TaslakOlustur() : null;
                var kalemler = recete is null
                    ? PerakendeKalemleri(urunler, perakendeler, birikimli)
                    : recete.Satirlar.Select(s => (s.Sira, s.KutuAdedi)).ToList();
                foreach (var (indeks, miktar) in kalemler)
                {
                    satilan[indeks] += miktar;
                }
                satislar.Add(new PlanliSatis(gun, sira + 1, TurkiyeSaati.GunBaslangiciUtc(gun) + zamanlar[sira], _rastgele.Bool(0.55f), _rastgele.Bool(0.4f), kalemler, recete));
            }
        }

        var eskiPartiler = new StokPartisi?[urunler.Count];
        for (var i = 0; i < urunler.Count; i++)
        {
            var urun = urunler[i].Urun;
            var aylik = satilan[i] * 30.0 / GecmisGunSayisi;
            urun.KritikStokSeviyesiBelirle(DemoStokPlani.PahaliMi(urun.SatisFiyati)
                ? 0
                : Math.Clamp((int)Math.Round(aylik * 0.5), DemoStokPlani.EnAzKritikStok(urun.SatisFiyati), 30));
            baglam.Urunler.Add(urun);
            eskiPartiler[i] = PartileriEkle(baglam, urun, simdi, KalanMiktar(urun, aylik), satilan[i]);
        }

        _receteGecmisi = receteler;
        _satisPlani = satislar
            .Select(s => new HazirSatis(s, s.Kalemler.Select(k => (urunler[k.Sira].Urun, eskiPartiler[k.Sira]!, k.Miktar)).ToList()))
            .ToList();
    }

    private List<(int Sira, int Miktar)> PerakendeKalemleri(IReadOnlyList<(Urun Urun, double Populerlik)> urunler, IReadOnlyList<int> perakendeler, double[] birikimli)
    {
        var kalemler = new List<(int Sira, int Miktar)>();
        var kalemSayisi = DemoStokPlani.KalemSayisi(_rastgele);
        for (var k = 0; k < kalemSayisi; k++)
        {
            var secim = Array.BinarySearch(birikimli, _rastgele.Double() * birikimli[^1]);
            var indeks = perakendeler[Math.Min(perakendeler.Count - 1, secim < 0 ? ~secim : secim)];
            if (kalemler.Any(x => x.Sira == indeks))
            {
                continue;
            }
            kalemler.Add((indeks, urunler[indeks].Urun is IlacDisiUrun && _rastgele.Bool(0.15f) ? 2 : 1));
        }
        return kalemler;
    }

    public static readonly IReadOnlyList<ItsFarkTuru> DemoItsFarklari =
    [
        ItsFarkTuru.SatisTusunaBasilmamis,
        ItsFarkTuru.StokKaydiYok,
        ItsFarkTuru.SatisTusunaBasilmamis,
        ItsFarkTuru.AlimBildirilmemis,
        ItsFarkTuru.SatisTusunaBasilmamis,
        ItsFarkTuru.StokKaydiYok,
        ItsFarkTuru.DeaktifKutuStokta
    ];

    private void ItsKayitlariniEkle(LigantaDbContext baglam)
    {
        var aralik = Math.Max(1, _kutular.Count / (DemoItsFarklari.Count + 1));
        for (var i = 0; i < _kutular.Count; i++)
        {
            var kutu = _kutular[i];
            ItsFarkTuru? fark = i > 0 && i % aralik == 0 && i / aralik <= DemoItsFarklari.Count ? DemoItsFarklari[i / aralik - 1] : null;
            if (fark != ItsFarkTuru.AlimBildirilmemis)
            {
                ItsKaydiEkle(baglam, kutu, kutu.SeriNo, fark switch
                {
                    ItsFarkTuru.SatisTusunaBasilmamis => ItsKutuDurumu.Satildi,
                    ItsFarkTuru.DeaktifKutuStokta => ItsKutuDurumu.Deaktif,
                    _ => ItsKutuDurumu.Eczanede
                });
            }
            if (fark == ItsFarkTuru.StokKaydiYok)
            {
                ItsKaydiEkle(baglam, kutu, YeniSeriNo(), ItsKutuDurumu.Eczanede);
            }
        }
    }

    private async Task KarekodListeleriniYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal)
    {
        var ornekler = _kutular.Where((_, sira) => sira % Math.Max(1, _kutular.Count / 6) == 3).Take(5).ToList();
        _kutular.Clear();
        var kalfa = await baglam.Kullanicilar.Where(k => k.Rol == Rol.Kalfa).OrderBy(k => k.OlusturmaTarihi).FirstOrDefaultAsync(iptal);
        if (kalfa is null || ornekler.Count < 5)
        {
            return;
        }
        (DeaktivasyonNedeni Neden, string Aciklama, int GunOnce)[] kapatilanlar =
        [
            (DeaktivasyonNedeni.Kirildi, "Raftan düştü, kutusu ezildi", 12),
            (DeaktivasyonNedeni.Kayip, "Sayımda bulunamadı", 4)
        ];
        (BozukKarekodSorunu Sorun, string Depo, string Not, int Adim)[] bozuklar =
        [
            (BozukKarekodSorunu.Okunmuyor, "Örnek Ecza Deposu", "Baskı silik, okuyucu görmüyor", 0),
            (BozukKarekodSorunu.BilgisiYanlis, "Örnek Ecza Deposu", "Kutudaki miat ile karekoddaki miat farklı", 1),
            (BozukKarekodSorunu.ItsKabulEtmiyor, "Deneme Ecza Deposu", "Yeni kutu gönderildi", 2)
        ];
        var partiIdleri = ornekler.Select(k => k.StokPartisiId).ToList();
        var urunIdleri = await baglam.StokPartileri.Where(p => partiIdleri.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.UrunId, iptal);
        for (var i = 0; i < kapatilanlar.Length; i++)
        {
            var (ornek, (neden, aciklama, gunOnce)) = (ornekler[i], kapatilanlar[i]);
            var zaman = simdi.AddDays(-gunOnce);
            var kutu = new KarekodKutu(ornek.Gtin, YeniSeriNo(), ornek.PartiNo, ornek.SonKullanmaTarihi, ornek.StokPartisiId);
            kutu.ImhaEt(zaman);
            var bildirim = new ItsBildirimi(kutu, ItsBildirimTuru.Deaktivasyon, zaman);
            bildirim.Gonderildi(zaman);
            baglam.KarekodKutulari.Add(kutu);
            baglam.ItsBildirimleri.Add(bildirim);
            baglam.Deaktivasyonlar.Add(new Deaktivasyon(kutu, neden, aciklama, zaman, kalfa.Id));
            baglam.StokHareketleri.Add(new StokHareketi(urunIdleri[kutu.StokPartisiId], kutu.StokPartisiId, StokHareketTuru.MalKabul, 1, zaman.AddDays(-30), GirisAciklamasi));
            baglam.StokHareketleri.Add(new StokHareketi(urunIdleri[kutu.StokPartisiId], kutu.StokPartisiId, StokHareketTuru.Imha, 1, zaman, $"Deaktivasyon, seri no {kutu.SeriNo}: {Deaktivasyon.NedenAdi(neden)}"));
            ItsKaydiEkle(baglam, kutu, kutu.SeriNo, ItsKutuDurumu.Deaktif);
        }
        for (var i = 0; i < bozuklar.Length; i++)
        {
            var (sorun, depo, not, adim) = bozuklar[i];
            var zaman = simdi.AddDays(-2 - 3 * i);
            var kayit = new BozukKarekod(urunIdleri[ornekler[kapatilanlar.Length + i].StokPartisiId], sorun, depo, not, zaman, kalfa.Id);
            for (var a = 0; a < adim; a++)
            {
                kayit.Ilerlet(zaman.AddDays(a + 0.5));
            }
            baglam.BozukKarekodlar.Add(kayit);
        }
        await baglam.SaveChangesAsync(iptal);
    }

    private static void ItsKaydiEkle(LigantaDbContext baglam, KarekodKutu kutu, string seriNo, ItsKutuDurumu durum) =>
        baglam.ItsSimulatorKutulari.Add(new ItsSimulatorKutusu(new ItsKutuKaydi(kutu.Gtin.Gtin14, seriNo, kutu.PartiNo, kutu.SonKullanmaTarihi, durum)));

    private int GecmisGunSayisi => _boyut == DemoVeriBoyutu.Tam ? DemoStokPlani.GecmisGunSayisi : KucukGecmisGunSayisi;

    private IEnumerable<DemoIlacSatiri> SecilenIlaclar()
    {
        if (_boyut == DemoVeriBoyutu.Tam)
        {
            return DemoUrunKatalogu.Ilaclar;
        }
        var gerekenler = DemoEReceteleri.IlacAdlari.Concat(DemoHastalar.SelectMany(h => h.Ilaclar).Select(i => i.Ad)).ToHashSet();
        return DemoUrunKatalogu.Ilaclar.Where((ilac, sira) => sira % KucukSecimAraligi == 0 || gerekenler.Contains(ilac.Ad));
    }

    private IEnumerable<DemoIlacDisiSatiri> SecilenIlacDisiUrunler() => _boyut == DemoVeriBoyutu.Tam
        ? DemoUrunKatalogu.IlacDisiUrunler
        : DemoUrunKatalogu.IlacDisiUrunler.Where((_, sira) => sira % KucukSecimAraligi == 0);

    private int KalanMiktar(Urun urun, double aylik)
    {
        if (DemoStokPlani.PahaliMi(urun.SatisFiyati))
        {
            return DemoStokPlani.PahaliIlacStogu(urun.SatisFiyati, _rastgele);
        }
        var zar = _rastgele.Double();
        if (zar < DemoStokPlani.TukenmisOrani)
        {
            return 0;
        }
        if (zar < DemoStokPlani.TukenmisOrani + DemoStokPlani.KritikOrani)
        {
            return Math.Max(1, _rastgele.Int(1, Math.Max(1, urun.KritikStokSeviyesi - 1)));
        }
        return urun.KritikStokSeviyesi + _rastgele.Int(1, Math.Max(urun.SatisFiyati > DemoStokPlani.SeyrekSatisSiniri ? 1 : 3, (int)Math.Round(aylik * 1.5)));
    }

    private StokPartisi? PartileriEkle(LigantaDbContext baglam, Urun urun, DateTime simdi, int kalan, int satilan)
    {
        if (kalan == 0 && satilan == 0)
        {
            return null;
        }
        var bugun = TurkiyeSaati.Gun(simdi);
        var ikiParti = kalan >= 4 && _rastgele.Bool(0.4f);
        var eskiKalan = ikiParti ? kalan / 3 : kalan;
        var miadiYakin = kalan > 0 && _rastgele.Bool((float)DemoStokPlani.MiadiYaklasanOrani);
        var eski = PartiOlustur(baglam, urun, simdi.Date.AddDays(-_rastgele.Int(DemoStokPlani.GecmisGunSayisi + 5, DemoStokPlani.GecmisGunSayisi + 40)),
            miadiYakin && !ikiParti ? bugun.AddDays(_rastgele.Int(20, 85)) : bugun.AddDays(_rastgele.Int(150, 600)), eskiKalan, eskiKalan + satilan);
        if (ikiParti)
        {
            PartiOlustur(baglam, urun, simdi.Date.AddDays(-_rastgele.Int(5, 40)),
                miadiYakin ? bugun.AddDays(_rastgele.Int(20, 85)) : bugun.AddDays(_rastgele.Int(300, 900)), kalan - eskiKalan, kalan - eskiKalan);
        }
        return eski;
    }

    private StokPartisi PartiOlustur(LigantaDbContext baglam, Urun urun, DateTime girisGunu, DateOnly sonKullanma, int kalan, int gelen)
    {
        string partiNo;
        do
        {
            partiNo = _rastgele.String2(7, PartiKarakterleri);
        }
        while (!_kullanilanPartiNolar.Add((urun.Id, partiNo)));
        var girisTarihi = DateTime.SpecifyKind(girisGunu, DateTimeKind.Utc).AddHours(_rastgele.Int(6, 12)).AddMinutes(_rastgele.Int(0, 59));
        var alisFiyati = (urun.SatisFiyati * _rastgele.Decimal(0.68m, 0.85m)).YuvarlaKurus();
        var parti = new StokPartisi(urun.Id, partiNo, sonKullanma, kalan, alisFiyati, girisTarihi);
        baglam.StokPartileri.Add(parti);
        if (urun.KarekodTakibiGerekir)
        {
            var gtin = new Barkod(urun.Barkod.Gtin14);
            for (var adet = 0; adet < kalan; adet++)
            {
                var kutu = new KarekodKutu(gtin, YeniSeriNo(), partiNo, sonKullanma, parti.Id);
                baglam.KarekodKutulari.Add(kutu);
                _kutular.Add(kutu);
            }
        }
        if (gelen > 0)
        {
            baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, gelen, girisTarihi, GirisAciklamasi));
        }
        return parti;
    }

    private Barkod YeniBarkod()
    {
        while (true)
        {
            var govde = BarkodOneki + _rastgele.ReplaceNumbers("#########");
            var deger = govde + Barkod.KontrolHanesiHesapla(govde);
            if (_kullanilanBarkodlar.Add(deger))
            {
                return new Barkod(deger);
            }
        }
    }

    private string YeniSeriNo()
    {
        while (true)
        {
            var seriNo = _rastgele.String2(12, SeriKarakterleri);
            if (_kullanilanSeriNolar.Add(seriNo))
            {
                return seriNo;
            }
        }
    }

    public sealed record DemoHesabi(string KullaniciAdi, string AdSoyad, Rol Rol, string Parola);

    public sealed record DemoEczaneTanimi(string Ad, string Il, string Ilce);

    private sealed record PlanliSatis(DateOnly Gun, int Sira, DateTime Zaman, bool Kart, bool Eczaci, IReadOnlyList<(int Sira, int Miktar)> Kalemler, DemoReceteTaslagi? Recete);

    private sealed record HazirSatis(PlanliSatis Plan, IReadOnlyList<(Urun Urun, StokPartisi Parti, int Miktar)> Kalemler);
}

internal static class KurusUzantisi
{
    public static decimal YuvarlaKurus(this decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);
}
