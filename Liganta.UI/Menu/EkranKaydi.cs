namespace Liganta.UI.Menu;

public sealed record EkranKaydi(
    EkranGrubu Grup,
    string Baslik,
    Keys Kisayol,
    string SvgSimge,
    Func<IServiceProvider, Control> Fabrika);
