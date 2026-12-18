namespace Liganta.Core.Kimlik;

public sealed record YeniKullaniciBilgisi(string AdSoyad, string KullaniciAdi, Rol Rol, string Parola, string ParolaTekrar)
{
    public override string ToString() => $"{AdSoyad} ({KullaniciAdi}, {RolYetkileri.RolAdi(Rol)})";
}
