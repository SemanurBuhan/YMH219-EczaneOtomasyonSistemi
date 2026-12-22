using Bogus;
using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Eczane;
using Liganta.Core.Hastalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Stok;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;
using Liganta.Data.Isler;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Demo;

public sealed class DemoVeriYukleyici
{
    public const int Tohum = 20261216;

    private const string BarkodOneki = "869";

    private const string PartiKarakterleri = "ABCDEFGHJKLMNPRSTUVYZ0123456789";

    private const string SeriKarakterleri = "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789";

    private const string GirisAciklamasi = "Demo veri girişi";

    public const string SifirlamaAciklamasi = "Demo verisi sıfırlandı";

    public const DenetimIslemi SifirlamaDenetimIslemi = DenetimIslemi.DemoVerisiSifirlandi;

    public static readonly IReadOnlyList<DemoHesabi> DemoHesaplari =
    [
        new("eczaci", "Yakup Buhan", Rol.Eczaci, "Eczaci2026"),
        new("kalfa", "Oğuzhan Dereköylü", Rol.Kalfa, "Kalfa2026"),
        new("muhasebeci", "Sevgül Ilgaztepe", Rol.Muhasebeci, "Muhasebe2026")
    ];

    public static readonly DemoEczaneTanimi DemoEczane = new("Kapitol Eczanesi", "Diyarbakır", "Bismil");

    private static readonly IReadOnlyList<IlacTanimi> Ilaclar =
    [
        new("Parasetamol 500 mg 20 tablet", "Parasetamol", "N02BE01", ReceteTuru.Normal, false),
        new("İbuprofen 400 mg 20 film tablet", "İbuprofen", "M01AE01", ReceteTuru.Normal, false),
        new("Naproksen sodyum 550 mg 20 film tablet", "Naproksen sodyum", "M01AE02", ReceteTuru.Normal, true),
        new("Diklofenak sodyum 75 mg 20 tablet", "Diklofenak sodyum", "M01AB05", ReceteTuru.Normal, true),
        new("Asetilsalisilik asit 100 mg 30 tablet", "Asetilsalisilik asit", "B01AC06", ReceteTuru.Normal, false),
        new("Amoksisilin 1000 mg 16 film tablet", "Amoksisilin", "J01CA04", ReceteTuru.Normal, true),
        new("Amoksisilin ve klavulanik asit 1000 mg 14 film tablet", "Amoksisilin, klavulanik asit", "J01CR02", ReceteTuru.Normal, true),
        new("Sefuroksim aksetil 500 mg 10 film tablet", "Sefuroksim aksetil", "J01DC02", ReceteTuru.Normal, true),
        new("Azitromisin 500 mg 3 film tablet", "Azitromisin", "J01FA10", ReceteTuru.Normal, true),
        new("Klaritromisin 500 mg 14 film tablet", "Klaritromisin", "J01FA09", ReceteTuru.Normal, true),
        new("Siprofloksasin 500 mg 14 film tablet", "Siprofloksasin", "J01MA02", ReceteTuru.Normal, true),
        new("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", ReceteTuru.Normal, true),
        new("Rosuvastatin 10 mg 28 film tablet", "Rosuvastatin", "C10AA07", ReceteTuru.Normal, true),
        new("Ezetimib 10 mg 28 tablet", "Ezetimib", "C10AX09", ReceteTuru.Normal, true),
        new("Metformin 1000 mg 100 film tablet", "Metformin hidroklorür", "A10BA02", ReceteTuru.Normal, true),
        new("Gliklazid 60 mg 30 değiştirilmiş salımlı tablet", "Gliklazid", "A10BB09", ReceteTuru.Normal, true),
        new("Amlodipin 10 mg 30 tablet", "Amlodipin besilat", "C08CA01", ReceteTuru.Normal, true),
        new("Ramipril 5 mg 28 tablet", "Ramipril", "C09AA05", ReceteTuru.Normal, true),
        new("Valsartan 160 mg 28 film tablet", "Valsartan", "C09CA03", ReceteTuru.Normal, true),
        new("Metoprolol süksinat 50 mg 30 uzatılmış salımlı tablet", "Metoprolol süksinat", "C07AB02", ReceteTuru.Normal, true),
        new("Levotiroksin sodyum 100 mcg 50 tablet", "Levotiroksin sodyum", "H03AA01", ReceteTuru.Normal, true),
        new("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", ReceteTuru.Normal, true),
        new("Omeprazol 20 mg 28 kapsül", "Omeprazol", "A02BC01", ReceteTuru.Normal, true),
        new("Lansoprazol 30 mg 28 kapsül", "Lansoprazol", "A02BC03", ReceteTuru.Normal, true),
        new("Montelukast 10 mg 28 film tablet", "Montelukast sodyum", "R03DC03", ReceteTuru.Normal, true),
        new("Setirizin 10 mg 20 film tablet", "Setirizin dihidroklorür", "R06AE07", ReceteTuru.Normal, false),
        new("Desloratadin 5 mg 20 film tablet", "Desloratadin", "R06AX27", ReceteTuru.Normal, true),
        new("Salbutamol 100 mcg inhaler 200 doz", "Salbutamol", "R03AC02", ReceteTuru.Normal, true),
        new("Flutikazon propiyonat 50 mcg nazal sprey 120 doz", "Flutikazon propiyonat", "R01AD08", ReceteTuru.Normal, true),
        new("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N03AX12", ReceteTuru.Normal, true),
        new("Sertralin 50 mg 28 film tablet", "Sertralin", "N06AB06", ReceteTuru.Normal, true),
        new("Essitalopram 10 mg 28 film tablet", "Essitalopram", "N06AB10", ReceteTuru.Normal, true),
        new("Finasterid 5 mg 28 film tablet", "Finasterid", "G04CB01", ReceteTuru.Normal, true),
        new("Enoksaparin sodyum 4000 IU 2 kullanıma hazır enjektör", "Enoksaparin sodyum", "B01AB05", ReceteTuru.Normal, true),
        new("Varfarin sodyum 5 mg 25 tablet", "Varfarin sodyum", "B01AA03", ReceteTuru.Normal, true),
        new("Klopidogrel 75 mg 28 film tablet", "Klopidogrel", "B01AC04", ReceteTuru.Normal, true),
        new("Morfin sülfat 10 mg 30 tablet", "Morfin sülfat", "N02AA01", ReceteTuru.Kirmizi, true),
        new("Fentanil 25 mcg/saat 5 transdermal flaster", "Fentanil", "N02AB03", ReceteTuru.Kirmizi, true),
        new("Metilfenidat 10 mg 30 tablet", "Metilfenidat hidroklorür", "N06BA04", ReceteTuru.Kirmizi, true),
        new("Alprazolam 0,5 mg 30 tablet", "Alprazolam", "N05BA12", ReceteTuru.Yesil, true),
        new("Diazepam 10 mg 25 tablet", "Diazepam", "N05BA01", ReceteTuru.Yesil, true),
        new("Klonazepam 2 mg 30 tablet", "Klonazepam", "N03AE01", ReceteTuru.Yesil, true)
    ];

    private static readonly IReadOnlyList<IlacDisiUrunTanimi> IlacDisiUrunler =
    [
        new("Nemlendirici yüz kremi 50 ml", UrunKategorisi.Dermokozmetik),
        new("Güneş koruyucu krem SPF 50 50 ml", UrunKategorisi.Dermokozmetik),
        new("Akneye eğilimli cilt için temizleme jeli 200 ml", UrunKategorisi.Dermokozmetik),
        new("Onarıcı dudak balmı 15 ml", UrunKategorisi.Dermokozmetik),
        new("Kuru cilt için vücut losyonu 400 ml", UrunKategorisi.Dermokozmetik),
        new("Dijital ateş ölçer", UrunKategorisi.MedikalMalzeme),
        new("Koldan ölçer tansiyon aleti", UrunKategorisi.MedikalMalzeme),
        new("Steril gazlı bez 10x10 cm 20 adet", UrunKategorisi.MedikalMalzeme),
        new("Elastik bandaj 10 cm", UrunKategorisi.MedikalMalzeme),
        new("Kan şekeri ölçüm stribi 50 adet", UrunKategorisi.MedikalMalzeme),
        new("Üç katlı cerrahi maske 50 adet", UrunKategorisi.MedikalMalzeme),
        new("Kalem tipi insülin iğne ucu 4 mm 100 adet", UrunKategorisi.MedikalMalzeme),
        new("D3 vitamini 1000 IU 60 tablet", UrunKategorisi.BesinTakviyesi),
        new("Omega 3 balık yağı 1000 mg 60 kapsül", UrunKategorisi.BesinTakviyesi),
        new("Magnezyum 250 mg 30 tablet", UrunKategorisi.BesinTakviyesi),
        new("C vitamini 1000 mg 20 efervesan tablet", UrunKategorisi.BesinTakviyesi),
        new("Bebek pişik kremi 100 ml", UrunKategorisi.BebekUrunu),
        new("Bebek şampuanı 300 ml", UrunKategorisi.BebekUrunu),
        new("Geniş ağızlı biberon 250 ml", UrunKategorisi.BebekUrunu),
        new("El dezenfektanı 500 ml", UrunKategorisi.Diger)
    ];

    private readonly HashSet<string> _kullanilanBarkodlar = [];

    private readonly HashSet<string> _kullanilanSeriNolar = [];

    private readonly IParolaOzetleyici _parolaOzetleyici;

    private Randomizer _rastgele = new(Tohum);

    public DemoVeriYukleyici()
        : this(new Pbkdf2ParolaOzetleyici())
    {
    }

    public DemoVeriYukleyici(IParolaOzetleyici parolaOzetleyici)
    {
        ArgumentNullException.ThrowIfNull(parolaOzetleyici);
        _parolaOzetleyici = parolaOzetleyici;
    }

    public async Task<bool> YukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        var urunlerEklendi = await UrunleriYukleAsync(baglam, simdi, iptal);
        var kullanicilarEklendi = await KullanicilariYukleAsync(baglam, simdi, iptal);
        var eczaneEklendi = await EczaneyiYukleAsync(baglam, simdi, iptal);
        var hastalarEklendi = await HastalariYukleAsync(baglam, simdi, iptal);
        var kurallarEklendi = await KurallariYukleAsync(baglam, simdi, iptal);
        var kesintilerEklendi = await KesintileriYukleAsync(baglam, simdi, iptal);
        return urunlerEklendi || kullanicilarEklendi || eczaneEklendi || hastalarEklendi || kurallarEklendi || kesintilerEklendi;
    }

    public async Task SifirlaAsync(LigantaDbContext baglam, DateTime simdi, string? sifirlayanKullaniciAdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        await using var islem = await baglam.Database.BeginTransactionAsync(iptal);
        if (baglam.Database.IsNpgsql())
        {
            await PostgreSqlSiraliIslem.VeriKilidiniTekBasinaAlAsync(baglam, iptal);
        }

        await TumVeriyiSilAsync(baglam, iptal);
        baglam.ChangeTracker.Clear();

        await UrunleriYukleAsync(baglam, simdi, iptal);
        await KullanicilariYukleAsync(baglam, simdi, iptal);
        await EczaneyiYukleAsync(baglam, simdi, iptal);
        await HastalariYukleAsync(baglam, simdi, iptal);
        await KurallariYukleAsync(baglam, simdi, iptal);
        await KesintileriYukleAsync(baglam, simdi, iptal);

        var kullaniciAdi = Kullanici.KullaniciAdiNormallestir(sifirlayanKullaniciAdi ?? string.Empty);
        var sifirlayan = kullaniciAdi.Length == 0
            ? null
            : await baglam.Kullanicilar.FirstOrDefaultAsync(k => k.KullaniciAdi == kullaniciAdi, iptal);

        baglam.DenetimKayitlari.Add(new DenetimKaydi(
            simdi,
            SifirlamaDenetimIslemi,
            sifirlayan?.Id,
            sifirlayan?.KullaniciAdi ?? (kullaniciAdi.Length == 0 ? null : kullaniciAdi),
            SifirlamaAciklamasi));
        await baglam.SaveChangesAsync(iptal);

        await islem.CommitAsync(iptal);
        baglam.ChangeTracker.Clear();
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

        await baglam.KesintiKayitlari.ExecuteDeleteAsync(iptal);
        await baglam.SutDuyurulari.ExecuteDeleteAsync(iptal);
        await baglam.GidenMesajlar.ExecuteDeleteAsync(iptal);
        await baglam.EslenenKutular.ExecuteDeleteAsync(iptal);
        await baglam.ReceteKalemleri.ExecuteDeleteAsync(iptal);
        await baglam.Receteler.ExecuteDeleteAsync(iptal);
        await baglam.Raporlar.ExecuteDeleteAsync(iptal);
        await baglam.SutKurallari.ExecuteDeleteAsync(iptal);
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

    private static readonly IReadOnlyList<DemoHastaTanimi> DemoHastalar =
    [
        new("Mehmet Kaya", "5321234567", 1959, true, [new("Ator 20 mg 30 tablet", -30, 30, 42), new("Glifor 1000 mg 100 tablet", -28, 30, 42)]),
        new("Fatma Şahin", "5332345678", 1964, false, [new("Coversyl 5 mg 30 tablet", -20, 30, null)]),
        new("Ali Demir", "5343456789", 1971, true, [new("Euthyrox 100 mcg 50 tablet", -27, 30, 4)]),
        new("Zeynep Arslan", "5354567890", 1980, false, [new("Lantus SoloStar kalem", -5, 30, null)]),
        new("Hasan Çelik", "5365678901", 1948, false, []),
        new("Elif Yıldırım", "5376789012", 1992, false, [new("Diamicron MR 60 mg 30 tablet", -35, 30, null)])
    ];

    public async Task<bool> HastalariYukleAsync(LigantaDbContext baglam, DateTime simdi, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(baglam);

        if (await baglam.Hastalar.AnyAsync(iptal))
        {
            return false;
        }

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
            foreach (var ilac in tanim.Ilaclar)
            {
                var rapor = ilac.RaporGun is { } gun ? bugun.AddDays(gun) : (DateOnly?)null;
                baglam.KronikIlaclar.Add(new KronikIlac(hasta.Id, ilac.Ad, null, bugun.AddDays(ilac.AlimGunFarki), ilac.SureGun, rapor, bugun));
            }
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

        Doldur(baglam, simdi);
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
        for (var sira = 0; sira < Ilaclar.Count; sira++)
        {
            var tanim = Ilaclar[sira];
            var ilac = new Ilac(
                tanim.Ad,
                YeniBarkod(),
                _rastgele.Decimal(35m, 950m).YuvarlaKurus(),
                10,
                _rastgele.Int(5, 20),
                tanim.EtkenMadde,
                tanim.ReceteTuru,
                tanim.AtcKodu,
                tanim.Receteli);
            baglam.Urunler.Add(ilac);
            PartileriEkle(baglam, ilac, simdi, KritikAltindaMi(sira));
        }

        for (var sira = 0; sira < IlacDisiUrunler.Count; sira++)
        {
            var tanim = IlacDisiUrunler[sira];
            var urun = new IlacDisiUrun(
                tanim.Ad,
                YeniBarkod(),
                _rastgele.Decimal(40m, 1500m).YuvarlaKurus(),
                20,
                _rastgele.Int(3, 12),
                tanim.Kategori);
            baglam.Urunler.Add(urun);
            PartileriEkle(baglam, urun, simdi, KritikAltindaMi(sira + 3));
        }
    }

    private static bool KritikAltindaMi(int sira) => sira % 7 == 3;

    private void PartileriEkle(LigantaDbContext baglam, Urun urun, DateTime simdi, bool kritikAltinda)
    {
        var partiSayisi = kritikAltinda ? 1 : _rastgele.Int(1, 3);
        var kullanilanPartiNolar = new HashSet<string>();

        for (var i = 0; i < partiSayisi; i++)
        {
            string partiNo;
            do
            {
                partiNo = _rastgele.String2(7, PartiKarakterleri);
            }
            while (!kullanilanPartiNolar.Add(partiNo));

            var girisTarihi = simdi.Date.AddDays(-_rastgele.Int(5, 150)).AddHours(_rastgele.Int(6, 15)).AddMinutes(_rastgele.Int(0, 59));
            var bugun = DateOnly.FromDateTime(simdi);
            var sonKullanma = _rastgele.Bool(0.3f)
                ? bugun.AddDays(_rastgele.Int(30, 90))
                : bugun.AddDays(_rastgele.Int(180, 900));

            var miktar = kritikAltinda
                ? Math.Max(1, urun.KritikStokSeviyesi / 3)
                : _rastgele.Int(Math.Max(2, urun.KritikStokSeviyesi / partiSayisi + 1), 30);

            var alisFiyati = (urun.SatisFiyati * _rastgele.Decimal(0.68m, 0.85m)).YuvarlaKurus();

            var parti = new StokPartisi(urun.Id, partiNo, sonKullanma, miktar, alisFiyati, girisTarihi);
            baglam.StokPartileri.Add(parti);

            if (urun.KarekodTakibiGerekir)
            {
                var gtin = new Barkod(urun.Barkod.Gtin14);
                for (var adet = 0; adet < miktar; adet++)
                {
                    baglam.KarekodKutulari.Add(new KarekodKutu(gtin, YeniSeriNo(), partiNo, sonKullanma, parti.Id));
                }
            }

            baglam.StokHareketleri.Add(new StokHareketi(urun.Id, parti.Id, StokHareketTuru.MalKabul, miktar, girisTarihi, GirisAciklamasi));
        }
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

    private sealed record DemoHastaTanimi(string AdSoyad, string Telefon, int DogumYili, bool SmsIzni, IReadOnlyList<DemoKronikIlacTanimi> Ilaclar);

    private sealed record DemoKronikIlacTanimi(string Ad, int AlimGunFarki, int SureGun, int? RaporGun);

    public sealed record DemoEczaneTanimi(string Ad, string Il, string Ilce);

    private sealed record IlacTanimi(string Ad, string EtkenMadde, string AtcKodu, ReceteTuru ReceteTuru, bool Receteli);

    private sealed record IlacDisiUrunTanimi(string Ad, UrunKategorisi Kategori);
}

internal static class KurusUzantisi
{
    public static decimal YuvarlaKurus(this decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);
}
