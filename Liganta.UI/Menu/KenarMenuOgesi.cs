namespace Liganta.UI.Menu;

public sealed record KenarMenuOgesi(object Anahtar, string Etiket, string SvgMetni, string? KisayolMetni = null);

public sealed record KenarMenuGrubu(string Baslik, IReadOnlyList<KenarMenuOgesi> Ogeler);
