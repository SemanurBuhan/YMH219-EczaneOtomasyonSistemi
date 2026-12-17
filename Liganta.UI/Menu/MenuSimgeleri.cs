namespace Liganta.UI.Menu;

public static class MenuSimgeleri
{
    private const string Baslangic = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"#CFE0DA\" stroke-width=\"1.7\" stroke-linecap=\"round\" stroke-linejoin=\"round\">";

    private const string Bitis = "</svg>";

    public static string StokKutusu { get; } = Baslangic +
        "<path d=\"M3 7.5 12 3l9 4.5v9L12 21l-9-4.5z\"/><path d=\"M3 7.5 12 12l9-4.5\"/><path d=\"M12 12v9\"/>" + Bitis;

    public static string FiyatEtiketi { get; } = Baslangic +
        "<path d=\"M3 12.5V4h8.5L21 13.5 13.5 21z\"/><circle cx=\"7.5\" cy=\"8.5\" r=\"1.2\"/>" + Bitis;

    public static string MalKabul { get; } = Baslangic +
        "<path d=\"M3 7.5 12 3l9 4.5v9L12 21l-9-4.5z\"/><path d=\"M12 12v5\"/><path d=\"M9.5 14.5 12 17l2.5-2.5\"/><path d=\"M3 7.5 12 12l9-4.5\"/>" + Bitis;
}
