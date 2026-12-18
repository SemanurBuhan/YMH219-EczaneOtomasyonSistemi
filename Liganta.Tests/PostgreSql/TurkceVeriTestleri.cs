using Liganta.Core.Urunler;
using Liganta.Data.Repolar;

namespace Liganta.Tests.PostgreSql;

[Collection(PostgreSqlKoleksiyonu.Ad)]
[Trait("Kategori", "PostgreSql")]
public sealed class TurkceVeriTestleri : IAsyncLifetime
{
    private static readonly string[] Adlar = ["Zeytinyağı", "Şampuan", "Su", "İlaç", "Ilık su", "Çay", "Cüzdan", "Öksürük", "Oksijen", "Gazlı bez", "Üzüm", "Ufak", "ASPIRIN 100 MG", "aspirin 500 mg"];

    private readonly PostgreSqlVeritabani _vt;

    public TurkceVeriTestleri(PostgreSqlVeritabani vt)
    {
        _vt = vt;
    }

    public async Task InitializeAsync()
    {
        await _vt.TemizleAsync();
        await using var baglam = _vt.YeniBaglam();
        var sira = 1;
        foreach (var ad in Adlar)
        {
            var onEk = $"86990000{sira++:0000}";
            baglam.Urunler.Add(new IlacDisiUrun(ad, new Barkod(onEk + Barkod.KontrolHanesiHesapla(onEk)), 10m, 20, 0, UrunKategorisi.Diger));
        }
        await baglam.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Urun_Listesi_Veritabanindan_Turkce_Alfabe_Sirasiyla_Gelir()
    {
        await using var baglam = _vt.YeniBaglam();

        var adlar = (await new UrunRepository(baglam).ListeleAsync(false)).Select(u => u.Ad).ToList();

        Assert.Equal(
            ["ASPIRIN 100 MG", "aspirin 500 mg", "Cüzdan", "Çay", "Gazlı bez", "Ilık su", "İlaç", "Oksijen", "Öksürük", "Su", "Şampuan", "Ufak", "Üzüm", "Zeytinyağı"],
            adlar);
    }

    [Fact]
    public async Task Kullanici_Listesi_Ad_Soyada_Gore_Turkce_Alfabe_Sirasiyla_Gelir()
    {
        await using (var yaz = _vt.YeniBaglam())
        {
            var sira = 0;
            var ozet = new Core.Kimlik.Pbkdf2ParolaOzetleyici(Bilgisayar.TestParolaTekrari).Ozetle("Deneme2026");
            foreach (var adSoyad in new[] { "Şule Kaya", "Ümit Er", "Cem Ak", "İsmail Işık", "Çağla Su", "Işıl Ay", "Sema Nur", "Ozan Tek", "Ömer Can" })
            {
                yaz.Kullanicilar.Add(new Core.Kimlik.Kullanici($"kullanici{sira++}", adSoyad, Core.Kimlik.Rol.Kalfa, ozet, DateTime.UtcNow));
            }
            await yaz.SaveChangesAsync();
        }
        await using var baglam = _vt.YeniBaglam();

        var adlar = (await new KullaniciRepository(baglam).ListeleAsync()).Select(k => k.AdSoyad).ToList();

        Assert.Equal(["Cem Ak", "Çağla Su", "Işıl Ay", "İsmail Işık", "Ozan Tek", "Ömer Can", "Sema Nur", "Şule Kaya", "Ümit Er"], adlar);
    }

    [Theory]
    [InlineData("aspirin", 2)]
    [InlineData("ASPİRİN", 2)]
    [InlineData("ılık", 1)]
    [InlineData("ILIK", 1)]
    [InlineData("su", 2)]
    [InlineData("%", 0)]
    [InlineData("_", 0)]
    [InlineData("'; DROP TABLE katalog.urunler; --", 0)]
    [InlineData("\\", 0)]
    public async Task Adla_Arama_Turkce_I_Farkini_Gozetmez_Ve_Ozel_Karakterleri_Duz_Metin_Sayar(string aranan, int beklenen)
    {
        await using var baglam = _vt.YeniBaglam();

        var bulunan = await new UrunRepository(baglam).AdaGoreAraAsync(aranan);

        Assert.Equal(beklenen, bulunan.Count);
        Assert.Equal((long)Adlar.Length, await _vt.TekDegerAsync<long>("SELECT count(*) FROM katalog.urunler"));
    }
}
