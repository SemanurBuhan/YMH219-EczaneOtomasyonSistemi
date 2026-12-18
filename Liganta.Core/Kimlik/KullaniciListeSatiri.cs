namespace Liganta.Core.Kimlik;

public sealed record KullaniciListeSatiri(
    Guid Id,
    string AdSoyad,
    string KullaniciAdi,
    string BasHarfler,
    Rol Rol,
    string RolAdi,
    string NelerYapabilir,
    DateTime? SonGirisTarihi,
    bool Aktif,
    bool KendisiMi)
{
    public string DurumMetni => Aktif ? "Aktif" : "Pasif";

    public static KullaniciListeSatiri Olustur(Kullanici kullanici, Guid? oturumKullaniciId)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        return new KullaniciListeSatiri(
            kullanici.Id,
            kullanici.AdSoyad,
            kullanici.KullaniciAdi,
            Kullanici.BasHarfleriGetir(kullanici.AdSoyad),
            kullanici.Rol,
            kullanici.RolAdi,
            RolYetkileri.NelerYapabilir(kullanici.Rol),
            kullanici.SonGirisTarihi,
            kullanici.Aktif,
            kullanici.Id == oturumKullaniciId);
    }
}
