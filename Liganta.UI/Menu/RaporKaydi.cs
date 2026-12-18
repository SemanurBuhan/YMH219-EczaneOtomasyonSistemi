using Liganta.Core.Kimlik;

namespace Liganta.UI.Menu;

public sealed record RaporKaydi(
    string Grup,
    string Baslik,
    Func<IServiceProvider, Control> Fabrika,
    Yetki GerekliYetki);
