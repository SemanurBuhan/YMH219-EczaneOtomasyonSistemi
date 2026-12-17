using Liganta.Core.Kimlik;

namespace Liganta.Core.Arayuzler;

public interface IYetkiDenetleyici
{
    bool YetkisiVarMi(Yetki yetki);

    void Gerektir(Yetki yetki);
}
