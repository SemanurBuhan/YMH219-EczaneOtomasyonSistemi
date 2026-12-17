namespace Liganta.UI.Menu;

public enum EkranGrubu
{
    GunIci,
    Urunler,
    HastalarVeKurum,
    Yonetim
}

public static class EkranGrubuUzantilari
{
    public static string Baslik(this EkranGrubu grup) => grup switch
    {
        EkranGrubu.GunIci => "Gün içi",
        EkranGrubu.Urunler => "Ürünler",
        EkranGrubu.HastalarVeKurum => "Hastalar ve kurum",
        EkranGrubu.Yonetim => "Yönetim",
        _ => throw new ArgumentOutOfRangeException(nameof(grup), grup, "Tanımsız ekran grubu.")
    };
}
