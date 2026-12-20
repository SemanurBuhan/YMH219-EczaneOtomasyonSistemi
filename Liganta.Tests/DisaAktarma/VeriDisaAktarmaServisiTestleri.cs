using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.DisaAktarma;
using Liganta.Core.Kimlik;
using Liganta.Tests.Sahteler;

namespace Liganta.Tests.DisaAktarma;

public class VeriDisaAktarmaServisiTestleri
{
    private sealed class SahteYazici : ITumVeriYazici
    {
        public int CagriSayisi { get; private set; }

        public Task<VeriDisaAktarimOzeti> ZipYazAsync(Stream hedef, CancellationToken iptal = default)
        {
            CagriSayisi++;
            return Task.FromResult(new VeriDisaAktarimOzeti(12, 345));
        }
    }

    private readonly SahteYazici _yazici = new();
    private readonly SahteDenetimKaydedici _denetim = new();

    private VeriDisaAktarmaServisi Servis(Rol rol)
    {
        var oturum = KimlikYardimcisi.OturumAc(rol);
        return new VeriDisaAktarmaServisi(_yazici, new OturumYetkiDenetleyicisi(oturum), _denetim);
    }

    [Theory]
    [InlineData(Rol.Eczaci)]
    [InlineData(Rol.Muhasebeci)]
    public async Task E16_Yetkili_Rol_Tum_Veriyi_Aktarir_Ve_Denetime_Yazilir(Rol rol)
    {
        var ozet = await Servis(rol).TumVeriyiAktarAsync(new MemoryStream());

        Assert.Equal(345, ozet.SatirSayisi);
        Assert.Contains(_denetim.Kayitlar, k => k.Islem == DenetimIslemi.TumVeriDisaAktarildi);
    }

    [Fact]
    public async Task Kalfa_Tum_Veriyi_Aktaramaz()
    {
        await Assert.ThrowsAsync<YetkisizIslemHatasi>(() => Servis(Rol.Kalfa).TumVeriyiAktarAsync(new MemoryStream()));

        Assert.Equal(0, _yazici.CagriSayisi);
    }
}
