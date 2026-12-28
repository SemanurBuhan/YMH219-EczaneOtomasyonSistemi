using Liganta.Core.Asistan;
using Liganta.Core.DisSistemler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut.Takip;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.Asistan;

public class AsistanAcilisiTestleri
{
    private static readonly DateTime Ogle = new(2026, 12, 28, 14, 0, 0);

    [Theory]
    [InlineData(Rol.Eczaci, "İyi günler, Ayşe")]
    [InlineData(Rol.Kalfa, "İyi günler, Ayşe. Size nasıl yardımcı olabilirim?")]
    [InlineData(Rol.Muhasebeci, "İyi günler, Ayşe. Size nasıl yardımcı olabilirim?")]
    public void Selam_Role_Gore_Verilir(Rol rol, string beklenen)
    {
        var sutGorur = AsistanAcilisi.SutGorurMu(new OturumYetkiDenetleyicisi(KimlikYardimcisi.OturumAc(rol)));

        Assert.Equal(rol == Rol.Eczaci, sutGorur);
        Assert.Equal(beklenen, AsistanAcilisi.Selam(Ogle, "Ayşe Deneme", sutGorur));
    }

    [Fact]
    public async Task E02_Acilis_Mesaji_Bekleyenleri_Sonradan_Gelen_Mesaj_Yeniyi_Yazar()
    {
        var duyurular = (await new GecmisSutDuyuruKaynagi(new Random(1)).DuyurulariGetirAsync(new DateOnly(2026, 12, 28)))
            .Select(t => new SutDuyurusu(t, Guid.NewGuid(), null, DateTime.UtcNow)).ToList();

        Assert.Equal("Onayınızı bekleyen 3 SUT değişikliği var.", AsistanAcilisi.DuyuruMesaji(duyurular, SutOzeti.Hazir, false)?.Metin);
        Assert.Equal("Onayınızı bekleyen 1 yeni SUT değişikliği var.", AsistanAcilisi.DuyuruMesaji(duyurular.Take(1).ToList(), SutOzeti.Hazir, true)?.Metin);
        Assert.Null(AsistanAcilisi.DuyuruMesaji([], SutOzeti.Hazir, true));
    }
}
