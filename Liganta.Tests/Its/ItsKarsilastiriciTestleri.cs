using Liganta.Core.Its;
using Liganta.Core.Stok;

namespace Liganta.Tests.Its;

public sealed class ItsKarsilastiriciTestleri
{
    private const string Gtin = "08699504010015";
    private static readonly DateOnly Skt = new(2028, 6, 30);

    private static YerelKutu Yerel(string seriNo, KarekodKutuDurumu durum) => new(Guid.NewGuid(), Guid.NewGuid(), "Parol", Gtin, seriNo, "L1", Skt, durum);

    private static ItsKutuKaydi Its(string seriNo, ItsKutuDurumu durum) => new(Gtin, seriNo, "L1", Skt, durum);

    [Theory]
    [InlineData(KarekodKutuDurumu.Stokta, ItsKutuDurumu.Satildi, ItsFarkTuru.SatisTusunaBasilmamis)]
    [InlineData(KarekodKutuDurumu.Stokta, ItsKutuDurumu.Deaktif, ItsFarkTuru.DeaktifKutuStokta)]
    [InlineData(KarekodKutuDurumu.Satildi, ItsKutuDurumu.Eczanede, ItsFarkTuru.SatisBildirilmemis)]
    [InlineData(KarekodKutuDurumu.ImhaEdildi, ItsKutuDurumu.Eczanede, ItsFarkTuru.DeaktivasyonBildirilmemis)]
    public void E11_Durumu_Tutmayan_Kutu_Nedeniyle_Bulunur(KarekodKutuDurumu yerel, ItsKutuDurumu its, ItsFarkTuru beklenen)
    {
        var fark = Assert.Single(ItsKarsilastirici.Karsilastir([Yerel("S1", yerel)], [Its("S1", its)]));

        Assert.Equal(beklenen, fark.Tur);
        Assert.NotEmpty(fark.Aciklama);
        Assert.NotEmpty(fark.ProgramDurumu);
        Assert.NotEmpty(fark.ItsDurumu);
    }

    [Theory]
    [InlineData(KarekodKutuDurumu.Stokta, ItsKutuDurumu.Eczanede)]
    [InlineData(KarekodKutuDurumu.Ayrildi, ItsKutuDurumu.Eczanede)]
    [InlineData(KarekodKutuDurumu.Satildi, ItsKutuDurumu.Satildi)]
    [InlineData(KarekodKutuDurumu.ImhaEdildi, ItsKutuDurumu.Deaktif)]
    public void E11_Tutan_Kutu_Listeye_Girmez(KarekodKutuDurumu yerel, ItsKutuDurumu its) =>
        Assert.Empty(ItsKarsilastirici.Karsilastir([Yerel("S1", yerel)], [Its("S1", its)]));

    [Fact]
    public void E11_Bir_Tarafta_Olmayan_Kutular_Iki_Yonde_De_Bulunur()
    {
        var urunId = Guid.NewGuid();

        var farklar = ItsKarsilastirici.Karsilastir(
            [Yerel("YEREL", KarekodKutuDurumu.Stokta)],
            [Its("ITSTE", ItsKutuDurumu.Eczanede), Its("ESKI", ItsKutuDurumu.Satildi)],
            urunler: new Dictionary<string, (Guid, string)> { [Gtin] = (urunId, "Parol") });

        Assert.Equal([ItsFarkTuru.StokKaydiYok, ItsFarkTuru.AlimBildirilmemis], farklar.Select(f => f.Tur));
        Assert.Equal(urunId, farklar[0].UrunId);
        Assert.Equal("ITSTE", farklar[0].SeriNo);
    }

    [Fact]
    public void E11_Urun_Karti_Olmayan_Kutu_Adsiz_Kalmaz()
    {
        var fark = Assert.Single(ItsKarsilastirici.Karsilastir([], [Its("S1", ItsKutuDurumu.Eczanede)]));

        Assert.Null(fark.UrunId);
        Assert.Equal(ItsKarsilastirici.BilinmeyenUrun, fark.UrunAdi);
    }

    [Fact]
    public void E11_Bildirimi_Sirada_Olan_Kutu_Oyle_Aciklanir()
    {
        var kutu = Yerel("S1", KarekodKutuDurumu.Satildi);

        var fark = Assert.Single(ItsKarsilastirici.Karsilastir([kutu], [Its("S1", ItsKutuDurumu.Eczanede)], new HashSet<Guid> { kutu.KutuId }));

        Assert.True(fark.BildirimSirada);
        Assert.Contains("sırada", fark.Aciklama);
    }
}
