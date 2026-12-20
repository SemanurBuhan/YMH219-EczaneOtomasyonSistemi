namespace Liganta.Core.Sut;

public enum RiskliIlacGrubu
{
    Statin = 0,
    EzetimibVeDigerLipid = 1,
    KanSekeriStribi = 2,
    IgneUcu = 3,
    LabaLamaIks = 4,
    Montelukast = 5,
    Gabapentin = 6,
    DmahHeparin = 7,
    FinasteridVeDutasterid = 8,
    EnteralBeslenme = 9,
    KirmiziRecete = 10
}

public static class RiskliIlacGrubuUzantilari
{
    public static string Ad(this RiskliIlacGrubu grup) => grup switch
    {
        RiskliIlacGrubu.Statin => "Statinler",
        RiskliIlacGrubu.EzetimibVeDigerLipid => "Ezetimib ve statin dışı lipid ilaçları",
        RiskliIlacGrubu.KanSekeriStribi => "Kan şekeri stribi",
        RiskliIlacGrubu.IgneUcu => "İğne ucu",
        RiskliIlacGrubu.LabaLamaIks => "LABA + LAMA + İKS",
        RiskliIlacGrubu.Montelukast => "Montelukast",
        RiskliIlacGrubu.Gabapentin => "Gabapentin",
        RiskliIlacGrubu.DmahHeparin => "DMAH (düşük molekül ağırlıklı heparin)",
        RiskliIlacGrubu.FinasteridVeDutasterid => "Finasterid ve dutasterid",
        RiskliIlacGrubu.EnteralBeslenme => "Enteral beslenme",
        RiskliIlacGrubu.KirmiziRecete => "Kırmızı reçete",
        _ => grup.ToString()
    };
}
