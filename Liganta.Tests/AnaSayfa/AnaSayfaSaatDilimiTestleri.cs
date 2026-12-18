using Liganta.Core.AnaSayfa;
using Liganta.Core.Karekod;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.AnaSayfa;

public class AnaSayfaSaatDilimiTestleri
{
    private readonly SahteUrunRepository _urunler = new();
    private readonly SahteStokRepository _stok = new();

    private AnaSayfaOzetServisi ServisKur(DateTime utc)
    {
        var saat = new SabitSaat(utc);
        return new AnaSayfaOzetServisi(new StokServisi(_urunler, _stok, new KarekodCozucu(), saat), _urunler, saat);
    }

    [Theory]
    [InlineData(1, 59, "İyi akşamlar")]
    [InlineData(2, 0, "Günaydın")]
    [InlineData(8, 59, "Günaydın")]
    [InlineData(9, 0, "İyi günler")]
    [InlineData(14, 59, "İyi günler")]
    [InlineData(15, 0, "İyi akşamlar")]
    public async Task F38_Selam_Utc_Degil_Turkiye_Saatine_Gore_Verilir(int saat, int dakika, string beklenen)
    {
        var servis = ServisKur(new DateTime(2026, 12, 18, saat, dakika, 0, DateTimeKind.Utc));

        var ozet = await servis.OzetGetirAsync();

        Assert.Equal(beklenen, ozet.Selam);
    }

    [Fact]
    public async Task F38_Utc_21_00_Gecince_Tarih_Metni_Ertesi_Gunu_Gosterir()
    {
        var oncesi = await ServisKur(new DateTime(2026, 12, 18, 20, 59, 0, DateTimeKind.Utc)).OzetGetirAsync();
        var sonrasi = await ServisKur(new DateTime(2026, 12, 18, 21, 0, 0, DateTimeKind.Utc)).OzetGetirAsync();

        Assert.Contains("18 Aralık 2026", oncesi.TarihMetni);
        Assert.Contains("19 Aralık 2026", sonrasi.TarihMetni);
        Assert.Contains("Cumartesi", sonrasi.TarihMetni, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("İyi akşamlar", sonrasi.Selam);
    }

    [Fact]
    public async Task F38_Miadi_Bugun_Dolan_Parti_Turkiye_Gunune_Gore_Bulunur()
    {
        var urun = new IlacDisiUrun("Deneme Ürünü", new Barkod("8699504010015"), 100m, 20, 0, UrunKategorisi.Diger);
        _urunler.Urunler.Add(urun);
        _stok.Partiler.Add(new StokPartisi(urun.Id, "L1", new DateOnly(2026, 12, 19), 4, 50m, new DateTime(2026, 1, 1)));

        var oncesi = await ServisKur(new DateTime(2026, 12, 18, 20, 30, 0, DateTimeKind.Utc)).IlgilenilecekIsleriGetirAsync();
        var sonrasi = await ServisKur(new DateTime(2026, 12, 18, 21, 30, 0, DateTimeKind.Utc)).IlgilenilecekIsleriGetirAsync();

        Assert.Contains("miadına 1 gün kaldı", Assert.Single(oncesi).Aciklama);
        Assert.Contains("miadı bugün doluyor", Assert.Single(sonrasi).Aciklama);
    }
}
