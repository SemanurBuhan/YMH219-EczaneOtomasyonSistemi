namespace Liganta.UI.UstCubuk;

public enum DisSistem
{
    Medula,
    Its,
    Pos
}

public enum BaglantiDurumu
{
    Bagli,
    Kuyrukta,
    Kopuk
}

public sealed record DisSistemDurumu(DisSistem Sistem, BaglantiDurumu Durum, string Aciklama)
{
    public string Ad => Sistem switch
    {
        DisSistem.Medula => "MEDULA",
        DisSistem.Its => "İTS",
        DisSistem.Pos => "POS",
        _ => throw new InvalidOperationException("Tanımsız dış sistem.")
    };
}
