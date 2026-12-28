using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class AsistanServisiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 22, 9, 0, 0);

    private readonly SahteAsistanSorgulari _sorgular = new();
    private readonly SahteSohbetIstemcisi _istemci = new();
    private readonly AsistanSohbeti _sohbet = new();

    private AsistanServisi Servis(bool yapayZeka = true, IYetkiDenetleyici? yetki = null) =>
        new(yapayZeka ? _istemci : null, _sorgular, new SabitSaat(Simdi), yetki);

    [Fact]
    public async Task E18_Nasil_Yaparim_Sorusu_Hazir_Rehberden_Gelir_Ve_Yapay_Zekaya_Gitmez()
    {
        var yanit = await Servis().SorAsync("Veresiye nasıl kapatılır?", _sohbet);

        Assert.Equal(YanitKaynagi.HazirRehber, yanit.Kaynak);
        Assert.Equal(ProgramEkrani.HastalarVeVeresiye, yanit.Hedef);
        Assert.True(yanit.Numarali);
        Assert.Contains(yanit.Maddeler, m => m.Contains("Tahsil et", StringComparison.Ordinal));
        Assert.Equal(0, _istemci.CagriSayisi);
    }

    [Fact]
    public async Task E20_Internet_Yokken_Rehber_Yine_Calisir()
    {
        _istemci.Hata(new HttpRequestException("Ağa ulaşılamadı"));

        var yanit = await Servis().SorAsync("Kasa nasıl", _sohbet);

        Assert.Equal(YanitKaynagi.Cevrimdisi, yanit.Kaynak);
        Assert.Equal(ProgramEkrani.Kasa, yanit.Hedef);
        Assert.NotEmpty(yanit.Maddeler);
    }

    [Fact]
    public async Task E20_Anahtar_Yokken_Genel_Soru_Kibar_Mesaj_Verir()
    {
        var yanit = await Servis(yapayZeka: false).SorAsync("Sefiller'in yazarı kim?", _sohbet);

        Assert.Equal(YanitKaynagi.Cevrimdisi, yanit.Kaynak);
        Assert.Contains("anahtarı tanımlı değil", yanit.Metin, StringComparison.Ordinal);
        Assert.NotEmpty(yanit.Maddeler);
    }

    [Fact]
    public async Task Genel_Kultur_Sorusuna_Modelin_Cevabi_Gosterilir()
    {
        _istemci.Yanit("{\"tur\":\"genel\",\"yanit\":\"Sefiller'in yazarı Victor Hugo'dur.\"}");

        var yanit = await Servis().SorAsync("Sefiller'in yazarı kim?", _sohbet);

        Assert.Equal("Sefiller'in yazarı Victor Hugo'dur.", yanit.Metin);
        Assert.Equal(YanitKaynagi.AnaModel, yanit.Kaynak);
        Assert.Equal(1, _istemci.CagriSayisi);
    }

    [Fact]
    public async Task Sayi_Sorusunda_Sayi_Hazir_Sorgudan_Gelir()
    {
        _sorgular.Urunler.Add(new UrunStokSatiri("Parol 500 mg 20 tablet", 34, 10));
        _istemci.Yanit("{\"tur\":\"sorgu\",\"sorgu\":\"StokDurumu\",\"urun\":\"Parol\",\"yanit\":\"Stokta 999 kutu var.\"}");

        var yanit = await Servis().SorAsync("Parol ne alemde, elde ne kadar kaldı?", _sohbet);

        Assert.Equal(YanitKaynagi.ProgramKayitlari, yanit.Kaynak);
        Assert.Equal("Parol 500 mg 20 tablet stokta 34 kutu var.", yanit.Metin);
        Assert.DoesNotContain("999", yanit.Metin, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Belirgin_Sayi_Sorusu_Yapay_Zekaya_Gitmeden_Yanitlanir()
    {
        _sorgular.Satis = new SatisToplami(12, 1234.5m);

        var yanit = await Servis().SorAsync("Bugün kaç satış yaptık?", _sohbet);

        Assert.Equal(0, _istemci.CagriSayisi);
        Assert.Contains("12 satış", yanit.Metin, StringComparison.Ordinal);
        Assert.Contains("1.234,50", yanit.Metin, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Model_Sayi_Uydurursa_Bulamadim_Denir()
    {
        _istemci.Yanit("{\"tur\":\"genel\",\"yanit\":\"Bu hafta 48.000 TL ciro yaptınız.\"}");

        var yanit = await Servis().SorAsync("Bu hafta ciro nasıl gitti", _sohbet);

        Assert.StartsWith(AsistanSorguYanitlayici.BulunamadiMetni, yanit.Metin, StringComparison.Ordinal);
        Assert.DoesNotContain("48.000", yanit.Metin, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Uygun_Sorgu_Yoksa_Bulamadim_Denir()
    {
        _istemci.Yanit("{\"tur\":\"sorgu\",\"sorgu\":\"OlmayanSorgu\"}");

        var yanit = await Servis().SorAsync("Geçen yılın kâr marjı neydi acaba", _sohbet);

        Assert.Equal(AsistanSorguYanitlayici.BulunamadiMetni, yanit.Metin);
    }

    [Fact]
    public async Task E04_Hasta_Adi_Tc_Ve_Telefon_Yapay_Zekaya_Gitmez()
    {
        _sorgular.HastaAdlari.Add("Mehmet Özkan");
        _istemci.Yanit("{\"tur\":\"genel\",\"yanit\":\"Bu kararı eczacınız verir.\"}");

        await Servis().SorAsync("MEHMET ÖZKAN, TC 12345678901, tel 0532 123 45 67 için bu ilaç uygun mu?", _sohbet);

        var giden = _istemci.TumMetin;
        Assert.DoesNotContain("Mehmet", giden, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Özkan", giden, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("12345678901", giden, StringComparison.Ordinal);
        Assert.DoesNotContain("123 45 67", giden, StringComparison.Ordinal);
        Assert.Contains(KisiselVeriMaskeleyici.HastaYerine, giden, StringComparison.Ordinal);
        Assert.Contains(KisiselVeriMaskeleyici.TcYerine, giden, StringComparison.Ordinal);
        Assert.Contains(KisiselVeriMaskeleyici.TelefonYerine, giden, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Onceki_Soru_Sonraki_Istekte_Hatirlanir()
    {
        _istemci.Yanit("{\"tur\":\"genel\",\"yanit\":\"Victor Hugo.\"}");
        _istemci.Yanit("{\"tur\":\"genel\",\"yanit\":\"1862'de yayımlandı.\"}");
        var servis = Servis();

        await servis.SorAsync("Sefiller'in yazarı kim?", _sohbet);
        await servis.SorAsync("Peki ne zaman yayımlandı?", _sohbet);

        var ikinci = _istemci.Cagrilar[1].Select(m => m.Text).ToList();
        Assert.Contains("Sefiller'in yazarı kim?", ikinci);
        Assert.Contains("Victor Hugo.", ikinci);
    }

    [Fact]
    public async Task Bozuk_Json_Gelirse_Metin_Oldugu_Gibi_Gosterilir()
    {
        _istemci.Yanit("Emin değilim, bunu bilmiyorum.");

        var yanit = await Servis().SorAsync("Ay'ın uydusu var mı", _sohbet);

        Assert.Equal("Emin değilim, bunu bilmiyorum.", yanit.Metin);
    }

    [Fact]
    public async Task Yetkisi_Olmayan_Kullanici_Veresiye_Toplamini_Goremez()
    {
        var yetki = new SahteYetki(Yetki.Satis, Yetki.ReceteKarsilama, Yetki.Hastalar);
        _sorgular.Veresiye = new VeresiyeToplami(3, 900m);

        var yanit = await Servis(yetki: yetki).SorAsync("Toplam veresiye borcu ne kadar?", _sohbet);

        Assert.Equal(AsistanSorguYanitlayici.YetkiYokMetni, yanit.Metin);
        Assert.DoesNotContain(nameof(IAsistanSorgulari.VeresiyeToplamiAsync), _sorgular.Cagrilar);
    }

    [Fact]
    public async Task E04_Uyari_Aciklamasi_Karari_Degistirmez_Ve_Kaynagi_Gosterir()
    {
        _sorgular.HastaAdlari.Add("Ayşe Demir");
        _istemci.Yanit("Bu ilaç için SUT'ta günlük en fazla doz sınırı var; reçetedeki doz bu sınırı aşıyor.");
        var istek = new UyariAciklamaIstegi("Gabapentin: Doz fazla", "Ayşe Demir için günlük doz 4500 mg; örnek kural sınırı 3600 mg.", "Örnek kural · SUT-4.2");

        var yanit = await Servis().AciklaAsync(istek);

        Assert.Equal(YanitKaynagi.AnaModel, yanit.Kaynak);
        Assert.Equal(AsistanServisi.KararNotu, yanit.Not);
        Assert.Contains("Örnek kural · SUT-4.2", yanit.Maddeler);
        Assert.Null(yanit.Hedef);
        Assert.DoesNotContain("Ayşe", _istemci.TumMetin, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("eczacının karar vereceğini", _istemci.TumMetin, StringComparison.Ordinal);
    }

    [Fact]
    public async Task E04_Deger_Eksik_Uyarisinda_Tahlil_Kurallari_Istege_Girer()
    {
        _istemci.Yanit("LDL değeri reçetede ya da raporda görünmüyor. Ne yapılacağına eczacı karar verir.");
        var istek = new UyariAciklamaIstegi("Ultrox 20 mg: Değer eksik", "LDL değeri reçetede ya da raporda görünmüyor; raporda LDL en az 130 mg/dL olmalı.", "Örnek kural · STATIN-LDL");

        var yanit = await Servis().AciklaAsync(istek);

        Assert.Contains("\"Değer eksik\" etiketi, tahlil (laboratuvar) değerinin görünmediğini ya da sınıra uymadığını anlatır; ilacın dozuyla ilgisi yoktur, bu uyarıda dozdan söz etme.", _istemci.TumMetin, StringComparison.Ordinal);
        Assert.Contains("Neyin eksik olduğunu yalnızca gerekçe satırından al; gerekçede olmayan bir sorun yazma.", _istemci.TumMetin, StringComparison.Ordinal);
        Assert.Contains("Uyarı: Ultrox 20 mg: Değer eksik", yanit.Maddeler);
    }

    [Fact]
    public async Task E04_Aciklama_Yapay_Zekaya_Ulasilamazsa_Kuralin_Kendi_Gerekcesi_Gosterilir()
    {
        _istemci.Hata(new HttpRequestException("Ağa ulaşılamadı"));
        var istek = new UyariAciklamaIstegi("Etkileşim: Varfarin ve Aspirin", "Kanama riski artar.", "Örnek kural · ETK-01");

        var yanit = await Servis().AciklaAsync(istek);

        Assert.Equal(YanitKaynagi.Cevrimdisi, yanit.Kaynak);
        Assert.Equal("Kanama riski artar.", yanit.Metin);
        Assert.Equal(AsistanServisi.KararNotu, yanit.Not);
    }

    [Fact]
    public async Task Bos_Soru_Ornek_Soru_Onerir()
    {
        var yanit = await Servis().SorAsync("   ", _sohbet);

        Assert.Equal(AsistanServisi.BosSoruMetni, yanit.Metin);
        Assert.Equal(0, _istemci.CagriSayisi);
    }

    private sealed class SahteYetki(params Yetki[] yetkiler) : IYetkiDenetleyici
    {
        public bool YetkisiVarMi(Yetki yetki) => yetkiler.Contains(yetki);

        public void Gerektir(Yetki yetki)
        {
            if (!YetkisiVarMi(yetki))
            {
                throw new InvalidOperationException();
            }
        }
    }
}
