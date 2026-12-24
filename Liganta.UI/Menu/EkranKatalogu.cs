using Liganta.Core.Arayuzler;
using Liganta.Core.Fiyatlar;
using Liganta.Core.Isler;
using Liganta.Core.Karekod;
using Liganta.Core.Kimlik;
using Liganta.UI.Ekranlar.Ayarlar;
using Liganta.UI.Ekranlar.AnaSayfa;
using Liganta.UI.Ekranlar.FiyatOnayi;
using Liganta.UI.Ekranlar.Hastalar;
using Liganta.UI.Ekranlar.ItsVeKarekod;
using Liganta.UI.Ekranlar.Kasa;
using Liganta.UI.Ekranlar.MalKabul;
using Liganta.UI.Ekranlar.PerakendeSatis;
using Liganta.UI.Ekranlar.Raporlar;
using Liganta.UI.Ekranlar.ReceteKarsilama;
using Liganta.UI.Ekranlar.Sayim;
using Liganta.UI.Ekranlar.SiparisVeAlim;
using Liganta.UI.Ekranlar.StokDosyasi;
using Liganta.UI.Ekranlar.StokVeUrunler;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ekranlar.UrunKarti;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;
using Liganta.UI.Uygulama;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Menu;

public static class EkranKatalogu
{
    public const string ItsBasligi = "İTS ve karekod";

    public const string KasaBasligi = "Kasa";

    public const string ReceteBasligi = "Reçete karşıla";

    public const string HastalarBasligi = "Hastalar ve veresiye";

    public const string SutTakibiBasligi = "SUT takibi";

    public const string AyarlarBasligi = "Ayarlar";

    public static IReadOnlyList<EkranKaydi> Ekranlar { get; } =
    [
        new EkranKaydi(EkranGrubu.GunIci, "Ana sayfa", Keys.None, MenuSimgeleri.AnaSayfa, AnaSayfaOlustur),
        new EkranKaydi(EkranGrubu.GunIci, ReceteBasligi, Keys.F4, MenuSimgeleri.Recete, ReceteKarsilamaOlustur, Yetki.ReceteKarsilama),
        new EkranKaydi(EkranGrubu.GunIci, "Perakende satış", Keys.F5, MenuSimgeleri.SatisCantasi, h => SatisOlustur(h), Yetki.Satis),
        new EkranKaydi(EkranGrubu.GunIci, KasaBasligi, Keys.None, MenuSimgeleri.Kasa, KasaOlustur),
        new EkranKaydi(EkranGrubu.Urunler, "Stok ve ürünler", Keys.None, MenuSimgeleri.StokKutusu, StokVeUrunlerOlustur, Yetki.StokGoruntuleme),
        new EkranKaydi(EkranGrubu.Urunler, "Sipariş ve alım", Keys.F7, MenuSimgeleri.SiparisVeAlim, SiparisVeAlimOlustur, Yetki.MalKabul),
        new EkranKaydi(EkranGrubu.Urunler, ItsBasligi, Keys.None, MenuSimgeleri.Karekod, ItsOlustur, Yetki.MalKabul),
        new EkranKaydi(EkranGrubu.HastalarVeKurum, HastalarBasligi, Keys.None, MenuSimgeleri.Hastalar, HastalarOlustur, Yetki.Hastalar, Yetki.CariVeVeresiye),
        new EkranKaydi(EkranGrubu.HastalarVeKurum, SutTakibiBasligi, Keys.None, MenuSimgeleri.SutTakibi, SutTakibiOlustur, Yetki.SutTakibi, Yetki.FaturaVeKurumlar),
        new EkranKaydi(EkranGrubu.Yonetim, "Raporlar", Keys.None, MenuSimgeleri.Raporlar, RaporlarOlustur, Yetki.Raporlar, Yetki.DenetimKaydi),
        new EkranKaydi(EkranGrubu.Yonetim, AyarlarBasligi, Keys.None, MenuSimgeleri.Ayarlar, AyarlarOlustur, Yetki.Ayarlar, Yetki.DisaAktarma)
    ];

    public static Control AltEkranOlustur(AltEkranTuru tur, IServiceProvider hizmetler) => tur switch
    {
        AltEkranTuru.StokSayimi => StokSayimiOlustur(hizmetler),
        AltEkranTuru.FiyatOnayi => FiyatOnayiOlustur(hizmetler),
        _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız alt ekran.")
    };

    private static Control FiyatOnayiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new FiyatOnayiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new FiyatOnayiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IFiyatListesiServisi>(),
            hizmetler.GetRequiredService<FiyatListesiOkuyucu>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return ekran;
    }

    public static Control SatisOlustur(IServiceProvider hizmetler, Guid? acilacakSatis = null)
    {
        var ekran = new SatisEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new SatisSunucusu(
            ekran,
            hizmetler.GetRequiredService<IServiceScopeFactory>(),
            hizmetler.GetRequiredService<IKarekodCozucu>(),
            hizmetler.GetRequiredService<IsTakipcisi>()),
            acilacakSatis);
        return ekran;
    }

    private static Control ReceteKarsilamaOlustur(IServiceProvider hizmetler)
    {
        var ekran = new ReceteKarsilamaEkrani(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>().YetkisiVarMi(Yetki.DisaAktarma));
        ekran.SunucuBagla(new ReceteKarsilamaSunucusu(
            ekran,
            hizmetler.GetRequiredService<IServiceScopeFactory>(),
            hizmetler.GetRequiredService<IKarekodCozucu>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<IsTakipcisi>()));
        return ekran;
    }

    private static Control KasaOlustur(IServiceProvider hizmetler) =>
        new KasaEkrani(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            hizmetler.GetRequiredService<IKasaServisi>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            hizmetler.GetRequiredService<IsTakipcisi>());

    private static Control ItsOlustur(IServiceProvider hizmetler)
    {
        var tema = hizmetler.GetRequiredService<TemaYoneticisi>();
        var kilit = hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit;
        var isler = hizmetler.GetRequiredService<IsTakipcisi>();
        var aktarabilir = hizmetler.GetRequiredService<IYetkiDenetleyici>().YetkisiVarMi(Yetki.DisaAktarma);
        return new SekmeliEkran(tema, ItsBasligi,
        [
            ("Stok karşılaştırma", () => Aktarmali(new KarsilastirmaBolumu(tema, hizmetler.GetRequiredService<IItsKarsilastirmaServisi>(), kilit, isler), aktarabilir)),
            ("Deaktivasyon", () => Aktarmali(new DeaktivasyonBolumu(tema, hizmetler.GetRequiredService<IDeaktivasyonServisi>(), kilit, isler), aktarabilir)),
            ("Bozuk karekodlar", () => Aktarmali(new BozukKarekodBolumu(tema, hizmetler.GetRequiredService<IBozukKarekodServisi>(), kilit, isler), aktarabilir))
        ]);
    }

    private static Control Aktarmali<TSatir>(TabloBolumu<TSatir> bolum, bool aktarabilir)
        where TSatir : class
    {
        if (aktarabilir)
        {
            bolum.AktarmayiAc();
        }
        return bolum;
    }

    private static Control SutTakibiOlustur(IServiceProvider hizmetler) =>
        new SutTakibiEkrani(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            hizmetler.GetRequiredService<ISutTakipServisi>(),
            hizmetler.GetRequiredService<IKesintiServisi>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            hizmetler.GetRequiredService<IsTakipcisi>());

    private static Control HastalarOlustur(IServiceProvider hizmetler) =>
        new HastalarEkrani(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            hizmetler.GetRequiredService<IHastaServisi>(),
            hizmetler.GetRequiredService<IKronikIlacServisi>(),
            hizmetler.GetRequiredService<ISmsServisi>(),
            hizmetler.GetRequiredService<ICariServisi>(),
            hizmetler.GetRequiredService<IYetkiDenetleyici>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            hizmetler.GetRequiredService<IsTakipcisi>());

    private static Control AnaSayfaOlustur(IServiceProvider hizmetler)
    {
        var ekran = new AnaSayfaEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.DosyaPenceresiBagla(hizmetler.GetRequiredService<IStokDosyasiPenceresi>());
        ekran.SunucuBagla(new AnaSayfaSunucusu(
            ekran,
            hizmetler.GetRequiredService<IAnaSayfaOzetServisi>(),
            hizmetler.GetRequiredService<IOturum>(),
            hizmetler.GetRequiredService<IBaslangicServisi>()),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return ekran;
    }

    private static Control AyarlarOlustur(IServiceProvider hizmetler)
    {
        var yetki = hizmetler.GetRequiredService<IYetkiDenetleyici>();
        var ekran = new AyarlarEkrani();
        ekran.BolumleriBagla(AyarBolumleri.Where(b => yetki.YetkisiVarMi(b.GerekliYetki)).ToList(), hizmetler);
        return ekran;
    }

    private static IReadOnlyList<AyarBolumu> AyarBolumleri { get; } =
    [
        new AyarBolumu("Kullanıcılar ve yetkiler", KullanicilarBolumuOlustur, Yetki.KullaniciYonetimi),
        new AyarBolumu("Görünüm", h => new GorunumBolumu(h.GetRequiredService<TemaYoneticisi>()), Yetki.Ayarlar),
        new AyarBolumu("Asistan", h => new AsistanAnahtarBolumu(h.GetRequiredService<TemaYoneticisi>(), h.GetService<IAsistanAnahtarServisi>()), Yetki.Ayarlar),
        new AyarBolumu("Verilerim", VeriDisaAktarmaOlustur, Yetki.DisaAktarma),
        new AyarBolumu("Demo paneli", DemoPaneliOlustur, Yetki.DemoPaneli)
    ];

    private static Control VeriDisaAktarmaOlustur(IServiceProvider hizmetler) =>
        new VeriDisaAktarmaBolumu(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            hizmetler.GetRequiredService<IVeriDisaAktarmaServisi>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            hizmetler.GetRequiredService<IsTakipcisi>());

    private static Control DemoPaneliOlustur(IServiceProvider hizmetler)
    {
        var bolum = new DemoPaneliBolumu(hizmetler.GetRequiredService<TemaYoneticisi>());
        bolum.SunucuBagla(new DemoPaneliSunucusu(
            bolum,
            hizmetler.GetRequiredService<ISimulatorAyarlari>(),
            new DemoVeriSifirlayici(hizmetler),
            hizmetler.GetRequiredService<IOturum>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            hizmetler.GetRequiredService<IDenetimKurcalayici>()),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return bolum;
    }

    private static Control KullanicilarBolumuOlustur(IServiceProvider hizmetler)
    {
        var tema = hizmetler.GetRequiredService<TemaYoneticisi>();
        var bolum = new KullanicilarBolumu(tema);
        bolum.SunucuBagla(new KullanicilarSunucusu(
            bolum,
            hizmetler.GetRequiredService<IKullaniciYonetimServisi>(),
            new KullaniciPencereleri(tema, hizmetler.GetRequiredService<IServiceScopeFactory>()),
            hizmetler.GetRequiredService<TimeProvider>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
            () => bolum.FindForm()),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return bolum;
    }

    private static Control RaporlarOlustur(IServiceProvider hizmetler)
    {
        var yetki = hizmetler.GetRequiredService<IYetkiDenetleyici>();
        return new SekmeliEkran(
            hizmetler.GetRequiredService<TemaYoneticisi>(),
            "Raporlar",
            RaporKatalogu.Raporlar
                .Where(r => yetki.YetkisiVarMi(r.GerekliYetki))
                .Select(r => (r.Baslik, (Func<Control>)(() => r.Fabrika(hizmetler))))
                .ToList());
    }

    private static Control StokSayimiOlustur(IServiceProvider hizmetler)
    {
        var ekran = new StokSayimiEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.SunucuBagla(new StokSayimiSunucusu(
            ekran,
            hizmetler.GetRequiredService<IStokSayimServisi>(),
            hizmetler.GetRequiredService<IUrunRepository>(),
            hizmetler.GetRequiredService<IKarekodCozucu>(),
            hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return ekran;
    }

    private static Control SiparisVeAlimOlustur(IServiceProvider hizmetler)
    {
        var malKabul = new MalKabulEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        malKabul.SunucuBagla(new MalKabulSunucusu(malKabul, hizmetler.GetRequiredService<IMalKabulOturumUretici>()),
            hizmetler.GetRequiredService<IsTakipcisi>());
        var ekran = new SiparisVeAlimEkrani(hizmetler.GetRequiredService<TemaYoneticisi>());
        ekran.MalKabulBagla(malKabul);
        var yetki = hizmetler.GetRequiredService<IYetkiDenetleyici>();
        if (yetki.YetkisiVarMi(Yetki.SiparisOnerisi))
        {
            ekran.OneriBagla(() => Aktarmali(
                new SiparisOnerisiBolumu(
                    hizmetler.GetRequiredService<TemaYoneticisi>(),
                    hizmetler.GetRequiredService<ISiparisOnerisiServisi>(),
                    hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit,
                    hizmetler.GetRequiredService<IsTakipcisi>()),
                yetki.YetkisiVarMi(Yetki.SiparisOnerisi)));
        }
        return ekran;
    }

    private static Control StokVeUrunlerOlustur(IServiceProvider hizmetler)
    {
        var tema = hizmetler.GetRequiredService<TemaYoneticisi>();
        var yetki = hizmetler.GetRequiredService<IYetkiDenetleyici>();
        var kilit = hizmetler.GetRequiredService<EkranVeriKilidi>().Kilit;
        var ekran = new StokVeUrunlerEkrani(tema);
        ekran.UrunKartiPenceresiBagla(new UrunKartiPenceresi(tema, hizmetler.GetRequiredService<IUrunKartiServisi>(), yetki, kilit));
        ekran.DosyaPenceresiBagla(hizmetler.GetRequiredService<IStokDosyasiPenceresi>());
        ekran.SunucuBagla(new StokVeUrunlerSunucusu(
            ekran,
            hizmetler.GetRequiredService<IUrunRepository>(),
            hizmetler.GetRequiredService<IStokRepository>(),
            hizmetler.GetRequiredService<IStokServisi>(),
            hizmetler.GetRequiredService<TimeProvider>(),
            yetki,
            kilit),
            hizmetler.GetRequiredService<IsTakipcisi>());
        return ekran;
    }
}
