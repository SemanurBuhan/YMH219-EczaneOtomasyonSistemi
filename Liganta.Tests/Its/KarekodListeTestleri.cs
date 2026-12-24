using Liganta.Core.Its;
using Liganta.Core.Stok;
using Liganta.Core.Urunler;

namespace Liganta.Tests.Its;

public sealed class KarekodListeTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 24, 14, 0, 0, DateTimeKind.Utc);

    private static KarekodKutu Kutu() => new(new Barkod("8699504010015"), "SN1", "L1", new DateOnly(2028, 6, 30), Guid.NewGuid());

    [Fact]
    public void E11_Diger_Nedeni_Aciklamasiz_Kabul_Edilmez()
    {
        Assert.Throws<ArgumentException>(() => new Deaktivasyon(Kutu(), DeaktivasyonNedeni.Diger, "  ", Simdi, Guid.NewGuid()));
        Assert.Equal("Numune", new Deaktivasyon(Kutu(), DeaktivasyonNedeni.Diger, " Numune ", Simdi, Guid.NewGuid()).Aciklama);
    }

    [Fact]
    public void E11_Bozuk_Karekod_Durumu_Sirayla_Ilerler()
    {
        var kayit = new BozukKarekod(Guid.NewGuid(), BozukKarekodSorunu.Okunmuyor, null, null, Simdi, Guid.NewGuid());

        kayit.Ilerlet(Simdi.AddDays(1));
        Assert.Equal(BozukKarekodDurumu.DepoyaBildirildi, kayit.Durum);
        kayit.Ilerlet(Simdi.AddDays(2));

        Assert.Equal((BozukKarekodDurumu.Cozuldu, Simdi.AddDays(2)), (kayit.Durum, kayit.SonDurumZamani!.Value));
        Assert.Throws<InvalidOperationException>(() => kayit.Ilerlet(Simdi.AddDays(3)));
    }

    [Fact]
    public void E11_Uzun_Not_Ve_Urunsuz_Kayit_Reddedilir()
    {
        Assert.Throws<ArgumentException>(() => new BozukKarekod(Guid.Empty, BozukKarekodSorunu.Okunmuyor, null, null, Simdi, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => new BozukKarekod(Guid.NewGuid(), BozukKarekodSorunu.Okunmuyor, null, new string('x', BozukKarekod.NotEnFazlaUzunluk + 1), Simdi, Guid.NewGuid()));
    }
}
