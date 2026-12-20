using Liganta.Core.Kimlik;

namespace Liganta.UI.Menu;

public sealed record EkranKaydi(
    EkranGrubu Grup,
    string Baslik,
    Keys Kisayol,
    string SvgSimge,
    Func<IServiceProvider, Control> Fabrika,
    Yetki? GerekliYetki = null,
    Yetki? AlternatifYetki = null);
