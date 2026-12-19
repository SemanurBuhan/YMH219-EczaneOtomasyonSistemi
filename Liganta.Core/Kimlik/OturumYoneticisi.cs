using Liganta.Core.Arayuzler;

namespace Liganta.Core.Kimlik;

public sealed class OturumYoneticisi : IOturum
{
    private readonly Lock _kilit = new();
    private OturumBilgisi? _bilgi;

    public event EventHandler<OturumDegistiOlayBilgisi>? OturumDegisti;

    public event EventHandler? GecersizKaldi;

    public void GecersizBildir()
    {
        if (AcikMi)
        {
            GecersizKaldi?.Invoke(this, EventArgs.Empty);
        }
    }

    public OturumBilgisi? Bilgi
    {
        get
        {
            lock (_kilit)
            {
                return _bilgi;
            }
        }
    }

    public bool AcikMi => Bilgi is not null;

    public Guid? KullaniciId => Bilgi?.KullaniciId;

    public string? KullaniciAdi => Bilgi?.KullaniciAdi;

    public string? AdSoyad => Bilgi?.AdSoyad;

    public Rol? Rol => Bilgi?.Rol;

    public DateTime? GirisZamani => Bilgi?.GirisZamani;

    public bool YetkisiVarMi(Yetki yetki) => Bilgi?.YetkisiVarMi(yetki) ?? false;

    public OturumBilgisi Baslat(Kullanici kullanici, DateTime girisZamani)
    {
        ArgumentNullException.ThrowIfNull(kullanici);
        if (!kullanici.Aktif)
        {
            throw new InvalidOperationException($"{kullanici.KullaniciAdi} kullanıcısı pasif; oturum açılamaz.");
        }

        var yeni = OturumBilgisi.KullanicidanOlustur(kullanici, girisZamani);
        OturumBilgisi? onceki;
        lock (_kilit)
        {
            onceki = _bilgi;
            _bilgi = yeni;
        }
        OturumDegisti?.Invoke(this, new OturumDegistiOlayBilgisi(onceki, yeni));
        return yeni;
    }

    public OturumBilgisi? Kapat()
    {
        OturumBilgisi? onceki;
        lock (_kilit)
        {
            onceki = _bilgi;
            _bilgi = null;
        }
        if (onceki is not null)
        {
            OturumDegisti?.Invoke(this, new OturumDegistiOlayBilgisi(onceki, null));
        }
        return onceki;
    }

    public override string ToString() => Bilgi is { } bilgi ? $"{bilgi.AdSoyad} ({bilgi.RolAdi})" : "Oturum kapalı";
}
