namespace Liganta.Data.YerelSunucu;

public sealed record YerelSunucuAyarlari(string ProgramKlasoru, string VeriKlasoru, string GunlukDosyasi)
{
    public const string KullaniciAdi = "liganta";

    public const string VeritabaniAdi = "liganta";

    public const string AnaSurum = "17";

    public const int IlkPort = 35432;

    public const int DenenecekPortSayisi = 50;

    public string KurulumKlasoru => VeriKlasoru + ".kuruluyor";

    public string Program(string ad) => Path.Combine(ProgramKlasoru, "bin", ad + ".exe");

    public bool ProgramVarMi => File.Exists(Program("pg_ctl")) && File.Exists(Program("postgres")) && File.Exists(Program("initdb"));
}
