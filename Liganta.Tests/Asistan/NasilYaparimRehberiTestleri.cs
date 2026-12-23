using Liganta.Core.Asistan;

namespace Liganta.Tests.Asistan;

public class NasilYaparimRehberiTestleri
{
    [Theory]
    [InlineData("Veresiye nasıl kapatılır?", "veresiye-tahsil")]
    [InlineData("Kasayı nasıl açarım?", "kasa-ac")]
    [InlineData("Gün sonu nasıl yapılır?", "gun-sonu")]
    [InlineData("Yeni kullanıcı nasıl eklenir?", "kullanici-ekle")]
    [InlineData("Miadı yaklaşanları nerede görürüm?", "miad")]
    [InlineData("E-reçete nasıl karşılanır?", "recete-karsila")]
    [InlineData("Hasta nasıl eklenir?", "hasta-ekle")]
    [InlineData("Parolamı nasıl değiştiririm?", "parola")]
    [InlineData("Giden kutusundaki reçeteleri nasıl gönderirim?", "giden-kutusu")]
    [InlineData("Stok sayımı nasıl yapılır?", "sayim")]
    [InlineData("SUT değişikliğini nasıl onaylarım?", "sut-degisikligi")]
    [InlineData("Kural hatalıysa nasıl bildiririm?", "sut-degisikligi")]
    [InlineData("Stok İTS ile tutmuyor, nasıl düzeltirim?", "its-karsilastirma")]
    public void E18_Nasil_Sorusu_Dogru_Rehbere_Kesin_Eslesir(string soru, string beklenen)
    {
        var eslesme = NasilYaparimRehberi.Eslestir(soru);

        Assert.NotNull(eslesme);
        Assert.Equal(beklenen, eslesme.Konu.Kimlik);
        Assert.True(eslesme.Kesin);
    }

    [Theory]
    [InlineData("Sefiller'in yazarı kim?")]
    [InlineData("asdfgh qwerty")]
    [InlineData("")]
    public void Eczane_Disi_Ya_Da_Anlamsiz_Soru_Rehbere_Eslesmez(string soru) =>
        Assert.Null(NasilYaparimRehberi.Eslestir(soru));

    [Fact]
    public void Belirsiz_Soru_Kesin_Sayilmaz()
    {
        var eslesme = NasilYaparimRehberi.Eslestir("nasıl eklenir");

        Assert.NotNull(eslesme);
        Assert.False(eslesme.Kesin);
    }

    [Fact]
    public void E20_Her_Konunun_Benzersiz_Kimligi_Adimlari_Ve_Hedef_Ekrani_Var()
    {
        var konular = NasilYaparimRehberi.Konular;

        Assert.True(konular.Count >= 20);
        Assert.Equal(konular.Count, konular.Select(k => k.Kimlik).Distinct().Count());
        Assert.All(konular, k =>
        {
            Assert.NotEmpty(k.Adimlar);
            Assert.True(Enum.IsDefined(k.Hedef));
            Assert.NotEmpty(k.Anahtarlar);
        });
    }

    [Fact]
    public void Kimlikle_Bulma_Buyuk_Kucuk_Harfe_Bakmaz()
    {
        Assert.Equal("gun-sonu", NasilYaparimRehberi.Bul(" GUN-SONU ")?.Kimlik);
        Assert.Null(NasilYaparimRehberi.Bul("olmayan-konu"));
        Assert.Null(NasilYaparimRehberi.Bul(null));
    }

    [Fact]
    public void Adimsiz_Rehber_Konusu_Olusturulamaz() =>
        Assert.Throws<ArgumentException>(() => new RehberKonusu("x", "X", "Özet", ProgramEkrani.Kasa, ["kasa"], []));

    [Fact]
    public void Sut_Degisikligi_Rehberi_Degisikligin_Reddedilemeyecegini_Soyler()
    {
        var konu = NasilYaparimRehberi.Bul("sut-degisikligi");

        Assert.NotNull(konu);
        Assert.Contains(konu.Adimlar, a => a.Contains("elle kontrol"));
        Assert.DoesNotContain(konu.Adimlar, a => a.Contains("Reddet"));
    }
}
