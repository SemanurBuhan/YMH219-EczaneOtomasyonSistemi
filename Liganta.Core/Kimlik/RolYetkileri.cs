using System.Collections.Frozen;

namespace Liganta.Core.Kimlik;

public static class RolYetkileri
{
    private static readonly FrozenDictionary<Rol, FrozenSet<Yetki>> Dagilim = new Dictionary<Rol, FrozenSet<Yetki>>
    {
        [Rol.Eczaci] = Enum.GetValues<Yetki>().ToFrozenSet(),
        [Rol.Kalfa] = new[]
        {
            Yetki.Satis,
            Yetki.ReceteKarsilama,
            Yetki.MalKabul,
            Yetki.StokGoruntuleme,
            Yetki.StokSayimi,
            Yetki.UrunKarti,
            Yetki.Hastalar,
            Yetki.SiparisOnerisi
        }.ToFrozenSet(),
        [Rol.Muhasebeci] = new[]
        {
            Yetki.FaturaVeKurumlar,
            Yetki.CariVeVeresiye,
            Yetki.KasaRaporlari,
            Yetki.Raporlar,
            Yetki.DisaAktarma,
            Yetki.StokGoruntuleme
        }.ToFrozenSet()
    }.ToFrozenDictionary();

    public static IReadOnlySet<Yetki> Yetkileri(Rol rol) =>
        Dagilim.TryGetValue(rol, out var yetkiler) ? yetkiler : FrozenSet<Yetki>.Empty;

    public static bool YetkisiVarMi(Rol rol, Yetki yetki) => Yetkileri(rol).Contains(yetki);

    public static IReadOnlyList<Rol> YetkisiOlanRoller(Yetki yetki) =>
        Enum.GetValues<Rol>().Where(r => YetkisiVarMi(r, yetki)).ToList();

    public static string RolAdi(Rol rol) => rol switch
    {
        Rol.Eczaci => "Eczacı",
        Rol.Kalfa => "Kalfa",
        Rol.Muhasebeci => "Muhasebeci",
        _ => rol.ToString()
    };

    public static string YetkiAdi(Yetki yetki) => yetki switch
    {
        Yetki.Satis => "Satış",
        Yetki.ReceteKarsilama => "Reçete karşılama",
        Yetki.MalKabul => "Mal kabul",
        Yetki.StokGoruntuleme => "Stok görüntüleme",
        Yetki.StokSayimi => "Stok sayımı",
        Yetki.UrunKarti => "Ürün kartı",
        Yetki.Hastalar => "Hastalar",
        Yetki.SiparisOnerisi => "Sipariş önerisi",
        Yetki.FaturaVeKurumlar => "Fatura ve kurumlar",
        Yetki.CariVeVeresiye => "Cari ve veresiye",
        Yetki.KasaRaporlari => "Kasa raporları",
        Yetki.Raporlar => "Raporlar",
        Yetki.DisaAktarma => "Dışa aktarma",
        Yetki.KullaniciYonetimi => "Kullanıcı yönetimi",
        Yetki.FiyatOnayi => "Fiyat onayı",
        Yetki.Ayarlar => "Ayarlar",
        Yetki.DemoPaneli => "Demo paneli",
        Yetki.DenetimKaydi => "Denetim kaydı",
        _ => yetki.ToString()
    };
}
