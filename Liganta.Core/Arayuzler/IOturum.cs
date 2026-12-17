using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IOturum
{
    event EventHandler<OturumDegistiOlayBilgisi>? OturumDegisti;

    OturumBilgisi? Bilgi { get; }

    bool AcikMi { get; }

    Guid? KullaniciId { get; }

    string? KullaniciAdi { get; }

    string? AdSoyad { get; }

    Rol? Rol { get; }

    DateTime? GirisZamani { get; }

    bool YetkisiVarMi(Yetki yetki);
}
