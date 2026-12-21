namespace Liganta.Core.Receteler;

public class Rapor
{
    public const int RaporNoEnFazlaUzunluk = 30;
    public const int TaniKoduEnFazlaUzunluk = 10;
    public const int TaniAdiEnFazlaUzunluk = 200;
    public const int DozEnFazlaUzunluk = 100;

    public Guid Id { get; private set; }

    public Guid HastaId { get; private set; }

    public string RaporNo { get; private set; }

    public string TaniKodu { get; private set; }

    public string? TaniAdi { get; private set; }

    public DateOnly Baslangic { get; private set; }

    public DateOnly Bitis { get; private set; }

    public string? Doz { get; private set; }

    protected Rapor()
    {
        RaporNo = null!;
        TaniKodu = null!;
    }

    public Rapor(Guid hastaId, string raporNo, string taniKodu, string? taniAdi, DateOnly baslangic, DateOnly bitis, string? doz = null)
    {
        if (hastaId == Guid.Empty)
        {
            throw new ReceteHatasi("Raporun hangi hastaya ait olduğu belli olmalı.");
        }
        if (bitis < baslangic)
        {
            throw new ReceteHatasi("Rapor bitiş tarihi başlangıçtan önce olamaz.");
        }
        Id = Guid.NewGuid();
        HastaId = hastaId;
        RaporNo = Zorunlu(raporNo, RaporNoEnFazlaUzunluk, "Rapor numarası");
        TaniKodu = Zorunlu(taniKodu, TaniKoduEnFazlaUzunluk, "Tanı kodu").ToUpperInvariant();
        TaniAdi = Secimli(taniAdi, TaniAdiEnFazlaUzunluk, "Tanı adı");
        Baslangic = baslangic;
        Bitis = bitis;
        Doz = Secimli(doz, DozEnFazlaUzunluk, "Rapordaki doz");
    }

    public bool GecerliMi(DateOnly gun) => gun >= Baslangic && gun <= Bitis;

    public int KalanGun(DateOnly gun) => Math.Max(0, Bitis.DayNumber - gun.DayNumber);

    internal static string Zorunlu(string? deger, int enFazla, string alan)
    {
        var temiz = (deger ?? string.Empty).Trim();
        if (temiz.Length == 0)
        {
            throw new ReceteHatasi($"{alan} boş olamaz.");
        }
        if (temiz.Length > enFazla)
        {
            throw new ReceteHatasi($"{alan} en fazla {enFazla} karakter olabilir.");
        }
        return temiz;
    }

    internal static string? Secimli(string? deger, int enFazla, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            return null;
        }
        return Zorunlu(deger, enFazla, alan);
    }
}
