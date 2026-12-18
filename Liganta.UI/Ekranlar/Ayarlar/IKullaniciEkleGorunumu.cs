using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public interface IKullaniciEkleGorunumu : IIslemPenceresiGorunumu
{
    string AdSoyad { get; }

    string KullaniciAdi { get; }

    Rol SeciliRol { get; }

    string Parola { get; }

    string ParolaTekrar { get; }
}
