namespace Liganta.UI.Menu;

public static class MenuSimgeleri
{
    private const string Baslangic = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"#CFE0DA\" stroke-width=\"1.9\" stroke-linecap=\"round\" stroke-linejoin=\"round\">";

    private const string Bitis = "</svg>";

    public static string OturumuKapat { get; } = Baslangic +
        "<path d=\"M15 4h4v16h-4M10 8l-4 4 4 4M6 12h10\"/>" + Bitis;

    public static string AnaSayfa { get; } = Baslangic +
        "<path d=\"M3 10.5 12 3l9 7.5V21h-6v-6H9v6H3z\"/>" + Bitis;

    public static string Recete { get; } = Baslangic +
        "<path d=\"M7 3h7l4 4v14H7z\"/><path d=\"M14 3v4h4\"/><path d=\"M10 11h5M10 15h5M10 19h3\"/>" + Bitis;

    public static string SatisCantasi { get; } = Baslangic +
        "<path d=\"M6 8h12l-1 12H7z\"/><path d=\"M9 8a3 3 0 0 1 6 0\"/>" + Bitis;

    public static string Hastalar { get; } = Baslangic +
        "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20a6.5 6.5 0 0 1 13 0\"/><path d=\"M16 4.8a3.5 3.5 0 0 1 0 6.4M18 14.2A6.5 6.5 0 0 1 21.5 20\"/>" + Bitis;

    public static string SutTakibi { get; } = Baslangic +
        "<path d=\"M4 4h11l5 5v11H4z\"/><path d=\"M15 4v5h5\"/><path d=\"M8 13l2.5 2.5L16 10\"/>" + Bitis;

    public static string Kasa { get; } = Baslangic +
        "<rect x=\"3\" y=\"6\" width=\"18\" height=\"12\" rx=\"2\"/><path d=\"M3 10h18M7 15h3\"/>" + Bitis;

    public static string StokKutusu { get; } = Baslangic +
        "<path d=\"M3 7.5 12 3l9 4.5v9L12 21l-9-4.5z\"/><path d=\"M3 7.5 12 12l9-4.5\"/><path d=\"M12 12v9\"/>" + Bitis;

    public static string Karekod { get; } = Baslangic +
        "<path d=\"M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4z\"/><path d=\"M14 14h2v2h-2zM18 14h2M14 18v2M18 18h2v2h-2z\"/>" + Bitis;

    public static string FiyatEtiketi { get; } = Baslangic +
        "<path d=\"M3 12.5V4h8.5L21 13.5 13.5 21z\"/><circle cx=\"7.5\" cy=\"8.5\" r=\"1.2\"/>" + Bitis;

    public static string SayimListesi { get; } = Baslangic +
        "<rect x=\"5\" y=\"4\" width=\"14\" height=\"17\" rx=\"2\"/><path d=\"M9 4V3h6v1\"/><path d=\"m8.5 12.5 2 2 4-4\"/><path d=\"M8.5 18h7\"/>" + Bitis;

    public static string Ayarlar { get; } = Baslangic +
        "<path d=\"M4 7h9M17 7h3M4 17h3M11 17h9\"/><circle cx=\"15\" cy=\"7\" r=\"2\"/><circle cx=\"9\" cy=\"17\" r=\"2\"/>" + Bitis;

    public static string Raporlar { get; } = Baslangic +
        "<path d=\"M4 20V10M10 20V4M16 20v-7M22 20H2\"/>" + Bitis;

    public static string DenetimKalkani { get; } = Baslangic +
        "<path d=\"M12 3 4.5 6v5.5c0 4.6 3.1 8.1 7.5 9.5 4.4-1.4 7.5-4.9 7.5-9.5V6z\"/><path d=\"m9 12 2.2 2.2L15.5 10\"/>" + Bitis;

    public static string SiparisVeAlim { get; } = Baslangic +
        "<path d=\"M3 6h11v9H3zM14 9h4l3 3v3h-7zM7 19a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3zM17 19a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3z\"/>" + Bitis;
}
