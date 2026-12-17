namespace Liganta.Core.Kimlik;

public sealed record OturumBilgisi(Guid KullaniciId, string KullaniciAdi, string AdSoyad, Rol Rol, DateTime GirisZamani)
{
    public string RolAdi => RolYetkileri.RolAdi(Rol);

    public bool YetkisiVarMi(Yetki yetki) => RolYetkileri.YetkisiVarMi(Rol, yetki);

    public static OturumBilgisi KullanicidanOlustur(Kullanici kullanici, DateTime girisZamani)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        return new OturumBilgisi(kullanici.Id, kullanici.KullaniciAdi, kullanici.AdSoyad, kullanici.Rol, girisZamani);
    }
}
