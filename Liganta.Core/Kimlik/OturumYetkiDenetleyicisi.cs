using Liganta.Core.Arayuzler;

namespace Liganta.Core.Kimlik;

public sealed class OturumYetkiDenetleyicisi : IYetkiDenetleyici
{
    private readonly IOturum _oturum;

    public OturumYetkiDenetleyicisi(IOturum oturum)
    {
        ArgumentNullException.ThrowIfNull(oturum);
        _oturum = oturum;
    }

    public bool YetkisiVarMi(Yetki yetki) => _oturum.Bilgi?.YetkisiVarMi(yetki) ?? false;

    public void Gerektir(Yetki yetki)
    {
        var bilgi = _oturum.Bilgi;
        if (bilgi is null || !bilgi.YetkisiVarMi(yetki))
        {
            throw new YetkisizIslemHatasi(yetki, bilgi is not null);
        }
    }
}
