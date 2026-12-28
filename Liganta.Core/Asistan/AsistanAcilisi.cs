using Liganta.Core.AnaSayfa;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Asistan;

public static class AsistanAcilisi
{
    public const int DuyuruSiniri = 3;

    public const string YardimMetni = "Size nasıl yardımcı olabilirim?";

    public const string YeniDuyuruYokMetni = "Bugün yeni SUT duyurusu yok. " + YardimMetni;

    public static bool SutGorurMu(IYetkiDenetleyici yetki)
    {
        ArgumentNullException.ThrowIfNull(yetki);
        return yetki.YetkisiVarMi(Yetki.SutTakibi);
    }

    public static string Selam(DateTime zaman, string? adSoyad, bool sutGorur) =>
        sutGorur ? GunSelami.KisiyeSelam(zaman, adSoyad) : GunSelami.AsistanSelami(zaman, adSoyad);

    public static AsistanYaniti? DuyuruMesaji(IReadOnlyList<SutDuyurusu> okunmamislar, Func<SutDuyurusu, SutOzeti> ozet, bool sonradanMi)
    {
        ArgumentNullException.ThrowIfNull(okunmamislar);
        return okunmamislar.Count == 0 ? null : SutMesaji.Bekleyenler(okunmamislar, ozet, DuyuruSiniri, sonradanMi);
    }
}
