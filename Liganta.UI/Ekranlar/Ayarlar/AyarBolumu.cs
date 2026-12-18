using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public sealed record AyarBolumu(
    string Baslik,
    Func<IServiceProvider, Control> Fabrika,
    Yetki GerekliYetki);
