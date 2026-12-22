using Liganta.Core.Denetim;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Sut;

public class SutTakipServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly OcakBiri = new(2027, 1, 1);

    private readonly SahteSutTakipRepository _depo = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    public SutTakipServisiTestleri()
    {
        _depo.Kurallar.AddRange(RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
    }

    private SutTakipServisi Servis(Rol rol = Rol.Eczaci)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        _depo.KullaniciAdlari[oturum.KullaniciId!.Value] = oturum.AdSoyad!;
        return new SutTakipServisi(new OrnekSutDuyuruKaynagi(), _depo, new OturumYetkiDenetleyicisi(oturum), oturum, new SabitSaat(Simdi), _denetim);
    }

    private SutDuyurusu Duyuru(string baslikParcasi) => _depo.Duyurular.Single(d => d.Baslik.Contains(baslikParcasi));

    private SutKurali Taslak(SutDuyurusu duyuru) => _depo.Kurallar.Single(k => k.Id == duyuru.KuralId);

    [Fact]
    public async Task E02_Tarama_Degisiklikleri_Onaysiz_Kural_Taslagiyla_Ekler_Ve_Ikinci_Taramada_Tekrarlamaz()
    {
        var servis = Servis();

        var ilk = await servis.TaraAsync();
        var ikinci = await servis.TaraAsync();

        Assert.Equal(3, ilk.YeniSayisi);
        Assert.True(ilk.OrnekKaynak);
        Assert.Equal(0, ikinci.YeniSayisi);
        Assert.Equal(3, _depo.Duyurular.Count);
        Assert.All(_depo.Duyurular, d => Assert.Equal(SutDuyuruDurumu.Bekliyor, d.Durum));
        Assert.All(_depo.Duyurular.Select(Taslak), k => Assert.False(k.OnayliMi));
    }

    [Fact]
    public async Task E02_Onaylanmayan_Degisiklik_Hicbir_Tarihte_Kurala_Girmez()
    {
        await Servis().TaraAsync();

        foreach (var taslak in _depo.Duyurular.Select(Taslak))
        {
            Assert.False(taslak.TarihteGecerliMi(OcakBiri));
            Assert.False(taslak.TarihteGecerliMi(new DateOnly(2030, 1, 1)));
        }
    }

    [Fact]
    public async Task E02_Her_Kural_Taslagi_Tarihli_Ve_Kaynakli_Ornek_Kural_Olarak_Gelir()
    {
        await Servis().TaraAsync();

        foreach (var duyuru in _depo.Duyurular)
        {
            var taslak = Taslak(duyuru);
            Assert.Equal(duyuru.YururlukTarihi, taslak.GecerlilikBaslangic);
            Assert.True(taslak.OrnekMi, taslak.Kaynak);
            Assert.Contains(duyuru.KaynakNo, taslak.Kaynak);
            Assert.Contains(OrnekSutDuyuruKaynagi.OrnekNotu, duyuru.AsilMetin);
        }
    }

    [Fact]
    public async Task E02_Onaylanan_Degisiklik_Yururluk_Tarihinden_Itibaren_Gecerli_Olur_Eski_Surum_Bir_Gun_Once_Biter()
    {
        var servis = Servis();
        await servis.TaraAsync();
        var duyuru = Duyuru("Statin");
        var eski = _depo.Kurallar.Single(k => k.Kod == "STATIN-LDL" && k.OnayliMi);

        await servis.OnaylaAsync(duyuru.Id);

        var yeni = Taslak(duyuru);
        Assert.Equal(SutDuyuruDurumu.Onaylandi, duyuru.Durum);
        Assert.True(yeni.OnayliMi);
        Assert.False(yeni.TarihteGecerliMi(new DateOnly(2026, 12, 31)));
        Assert.True(yeni.TarihteGecerliMi(OcakBiri));
        Assert.Equal(new DateOnly(2026, 12, 31), eski.GecerlilikBitis);
        Assert.True(eski.TarihteGecerliMi(new DateOnly(2026, 12, 31)));
        Assert.False(eski.TarihteGecerliMi(OcakBiri));
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.SutDegisikligiOnaylandi && k.Aciklama!.Contains("STATIN-LDL"));
    }

    [Fact]
    public async Task E02_Reddedilen_Degisiklik_Kurala_Girmez_Nedeni_Kayitta_Kalir()
    {
        var servis = Servis();
        await servis.TaraAsync();
        var duyuru = Duyuru("Gabapentin");

        await servis.ReddetAsync(duyuru.Id, "Asıl metinde bu tanı kodları yok");

        Assert.Equal(SutDuyuruDurumu.Reddedildi, duyuru.Durum);
        Assert.Equal("Asıl metinde bu tanı kodları yok", duyuru.RetNedeni);
        Assert.False(Taslak(duyuru).OnayliMi);
        var ozet = await servis.OzetGetirAsync();
        var karar = Assert.Single(ozet.SonKararlar);
        Assert.Equal("Reddedildi", SutTakipOzeti.KararDurumMetni(karar, ozet.Bugun));
        Assert.Equal(2, ozet.Bekleyenler.Count);
    }

    [Fact]
    public async Task Nedensiz_Ret_Ve_Ikinci_Karar_Reddedilir()
    {
        var servis = Servis();
        await servis.TaraAsync();
        var duyuru = Duyuru("Enteral");

        await Assert.ThrowsAsync<SutHatasi>(() => servis.ReddetAsync(duyuru.Id, "  "));
        await servis.OnaylaAsync(duyuru.Id);
        var hata = await Assert.ThrowsAsync<SutHatasi>(() => servis.OnaylaAsync(duyuru.Id));
        Assert.Contains("zaten", hata.Message);
        await Assert.ThrowsAsync<SutHatasi>(() => servis.OnaylaAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Ozet_Gecerli_Kurallari_Bu_Ay_Degisenleri_Ve_Baslama_Tarihini_Gosterir()
    {
        var servis = Servis();
        await servis.TaraAsync();
        var once = await servis.OzetGetirAsync();

        await servis.OnaylaAsync(Duyuru("Statin").Id);
        await servis.OnaylaAsync(Duyuru("Gabapentin").Id);
        var sonra = await servis.OzetGetirAsync();

        Assert.Equal(11, once.ToplamKural);
        Assert.Equal(11, once.RiskliGrupSayisi);
        Assert.Equal(0, once.BuAyDegisen);
        Assert.Equal(3, once.Bekleyenler.Count);
        Assert.Equal(12, sonra.ToplamKural);
        Assert.Equal(2, sonra.BuAyDegisen);
        var statin = sonra.SonKararlar.Single(k => k.Baslik.Contains("Statin"));
        Assert.Equal("1 Ocak 2027 tarihinde başlar", SutTakipOzeti.KararDurumMetni(statin, sonra.Bugun));
        Assert.Equal("Yürürlükte", SutTakipOzeti.KararDurumMetni(sonra.SonKararlar.Single(k => k.Baslik.Contains("Gabapentin")), sonra.Bugun));
        Assert.Equal("Deneme Kullanıcı", statin.KararVeren);
    }

    [Fact]
    public async Task Kalfa_Ekrani_Goremez_Muhasebeci_Gorur_Ama_Onaylayamaz()
    {
        await Servis().TaraAsync();
        var id = Duyuru("Statin").Id;

        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).OzetGetirAsync());
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).TaraAsync());
        var muhasebeci = Servis(Rol.Muhasebeci);
        Assert.Equal(3, (await muhasebeci.OzetGetirAsync()).Bekleyenler.Count);
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebeci.OnaylaAsync(id));
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => muhasebeci.ReddetAsync(id, "Uygun değil"));
        Assert.Equal(SutDuyuruDurumu.Bekliyor, Duyuru("Statin").Durum);
    }

    [Fact]
    public void Kurala_Donusmus_Hali_Kapsam_Aciklama_Ve_Tarih_Icerir()
    {
        var kural = new SutKuralTaslagi("STATIN-LDL", RiskliIlacGrubu.Statin, "Statin için LDL bulunmalı", SutKuralTipi.LaboratuvarEsigi,
            SutKapsamTipi.Atc, "C10AA", "{}", SutKuralSonucu.Uyari, "Örnek kural: deneme").Olustur(OcakBiri);

        Assert.Equal("Statinler (ATC C10AA): Statin için LDL bulunmalı. Geçerlilik 1 Ocak 2027. Kod STATIN-LDL.", SutKuralMetni.KuralaDonusmusHali(kural));
    }
}
