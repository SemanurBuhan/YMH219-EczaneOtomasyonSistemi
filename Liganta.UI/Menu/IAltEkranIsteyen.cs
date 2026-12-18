namespace Liganta.UI.Menu;

public enum AltEkranTuru
{
    StokSayimi,
    FiyatOnayi
}

public interface IAltEkranIsteyen
{
    event EventHandler<AltEkranTuru>? AltEkranIstendi;
}
