using Liganta.Core.Asistan;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class EczaneSozluguTestleri
{
    [Theory]
    [InlineData("sut nedir", "SUT (Sağlık Uygulama Tebliği)")]
    [InlineData("SUT nedir?", "SUT (Sağlık Uygulama Tebliği)")]
    [InlineData("SUT'un amacı ne", "SUT (Sağlık Uygulama Tebliği)")]
    [InlineData("medula ne", "MEDULA")]
    [InlineData("MEDULA'nın ne işe yaradığını anlat", "MEDULA")]
    [InlineData("İTS ne işe yarar?", "İTS (İlaç Takip Sistemi)")]
    [InlineData("TİTCK açılımı nedir", "TİTCK (Türkiye İlaç ve Tıbbi Cihaz Kurumu)")]
    [InlineData("e-Nabız nedir", "e-Nabız")]
    [InlineData("provizyon ne demek", "Provizyon")]
    [InlineData("Katılım payı ne demek?", "Katılım payı")]
    [InlineData("karekodun anlamı ne", "Karekod")]
    [InlineData("miadı ne demek", "Miad")]
    [InlineData("eşdeğer ilaç nedir", "Eşdeğer ilaç")]
    [InlineData("etken madde ne demek", "Etken madde")]
    [InlineData("ATC kodu nedir", "ATC kodu")]
    [InlineData("yeşil reçete nedir", "Renkli reçeteler")]
    [InlineData("Giden kutusu ne işe yarar", "Giden kutusu")]
    [InlineData("veresiye ne demek", "Veresiye")]
    [InlineData("ilk biten ilk çıkar nedir", "İlk biten ilk çıkar")]
    [InlineData("SGK nedir", "SGK (Sosyal Güvenlik Kurumu)")]
    [InlineData("MEDULA", "MEDULA")]
    public void Tanim_Sorusu_Sozlukten_Cevaplanir(string soru, string terim)
    {
        var bulunan = EczaneSozlugu.Eslestir(soru);

        Assert.Equal(terim, Assert.Single(bulunan).Terim);
    }

    [Theory]
    [InlineData("süt nedir")]
    [InlineData("Giden kutusunda ne var?")]
    [InlineData("Toplam veresiye borcu ne kadar?")]
    [InlineData("Veresiye nasıl kapatılır?")]
    [InlineData("Sefiller'in yazarı kim?")]
    [InlineData("sütun nedir")]
    public void Tanim_Sorusu_Olmayan_Ya_Da_Sozlukte_Olmayan_Eslesmez(string soru) =>
        Assert.Empty(EczaneSozlugu.Eslestir(soru));

    [Theory]
    [InlineData("sut güncellendi mi")]
    [InlineData("sut değişti mi?")]
    [InlineData("yeni sut var mı")]
    [InlineData("its çalışıyor mu")]
    [InlineData("medula açık mı")]
    public void Terimle_Baslayan_Durum_Sorusu_Sozluk_Tanimi_Vermez(string soru) =>
        Assert.Empty(EczaneSozlugu.Eslestir(soru));

    [Theory]
    [InlineData("sut")]
    [InlineData("SUT ne demek")]
    [InlineData("Sağlık Uygulama Tebliği")]
    public void Sut_Tanimi_Aynen_Gelir_Ve_Sut_Takibini_Acar(string soru)
    {
        var madde = Assert.Single(EczaneSozlugu.Eslestir(soru));

        Assert.Equal(EczaneSozlugu.SutTerimi, madde.Terim);
        Assert.Equal(ProgramEkrani.SutTakibi, madde.Hedef);
    }

    [Theory]
    [InlineData("ilaç takip sistemi")]
    [InlineData("ilaç takip")]
    [InlineData("its")]
    public void Terimin_Kisa_Ve_Uzun_Adi_Tek_Basina_Tanim_Verir(string soru) =>
        Assert.Equal("İTS (İlaç Takip Sistemi)", Assert.Single(EczaneSozlugu.Eslestir(soru)).Terim);

    [Fact]
    public void Birden_Cok_Terim_Gecerse_Hepsi_Siraya_Gore_Doner()
    {
        var bulunan = EczaneSozlugu.Eslestir("SUT'ta rapor şartı ne demek?");

        Assert.Equal(["SUT (Sağlık Uygulama Tebliği)", "İlaç raporu"], bulunan.Select(m => m.Terim));
    }

    [Fact]
    public void Her_Maddenin_Tanimi_Ve_Anahtari_Var()
    {
        Assert.True(EczaneSozlugu.Maddeler.Count >= 18);
        Assert.All(EczaneSozlugu.Maddeler, m =>
        {
            Assert.NotEmpty(m.Anahtarlar);
            Assert.EndsWith(".", m.KisaTanim, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task Internet_Yokken_Sozluk_Cevap_Verir_Ve_Kaynagi_Yazar()
    {
        var servis = new AsistanServisi(null, new SahteAsistanSorgulari(), new SabitSaat(new DateTime(2026, 12, 22, 9, 0, 0)));

        var yanit = await servis.SorAsync("sut nedir", new AsistanSohbeti());

        Assert.Equal(YanitKaynagi.Sozluk, yanit.Kaynak);
        Assert.Equal("Kaynak: programın sözlüğü", yanit.KaynakMetni);
        Assert.Contains("Sağlık Uygulama Tebliği", yanit.Metin, StringComparison.Ordinal);
        Assert.DoesNotContain("stok", yanit.Metin, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Sozluk_Cevabi_Yapay_Zekaya_Istek_Atmaz()
    {
        var istemci = new SahteSohbetIstemcisi();
        var servis = new AsistanServisi(istemci, new SahteAsistanSorgulari(), new SabitSaat(new DateTime(2026, 12, 22, 9, 0, 0)));

        await servis.SorAsync("MEDULA ne işe yarar?", new AsistanSohbeti());

        Assert.Equal(0, istemci.CagriSayisi);
    }

    [Fact]
    public async Task Modele_Giden_Sistem_Metninde_Terimler_Var()
    {
        var istemci = new SahteSohbetIstemcisi().Yanit("{\"tur\":\"genel\",\"yanit\":\"Tamam.\"}");
        var servis = new AsistanServisi(istemci, new SahteAsistanSorgulari(), new SabitSaat(new DateTime(2026, 12, 22, 9, 0, 0)));

        await servis.SorAsync("Reçetede SUT'a uymayan bir şey olursa kim öder?", new AsistanSohbeti());

        var sistem = istemci.Cagrilar[0][0].Text;
        Assert.Contains("Sağlık Uygulama Tebliği", sistem, StringComparison.Ordinal);
        Assert.Contains("MEDULA", sistem, StringComparison.Ordinal);
        Assert.Contains("İlk biten ilk çıkar", sistem, StringComparison.Ordinal);
    }
}
