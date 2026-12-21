using Liganta.Core.Metin;

namespace Liganta.Core.Receteler;

public class ReceteKalemi
{
    public const int IlacAdiEnFazlaUzunluk = 200;
    public const int EtkenMaddeEnFazlaUzunluk = 300;
    public const int AtcKoduEnFazlaUzunluk = 10;
    public const int DozEnFazlaUzunluk = 30;
    public const int EnFazlaKutu = 99;
    public const int EnFazlaKullanimGunu = 365;

    private readonly List<EslenenKutu> _kutular = [];

    public Guid Id { get; private set; }

    public Guid ReceteId { get; private set; }

    public int SiraNo { get; private set; }

    public string IlacAdi { get; private set; }

    public string EtkenMadde { get; private set; }

    public string? AtcKodu { get; private set; }

    public string Doz { get; private set; }

    public int KutuAdedi { get; private set; }

    public int KullanimSuresiGun { get; private set; }

    public Guid? RaporId { get; private set; }

    public decimal KatilimPayi { get; private set; }

    public IReadOnlyList<EslenenKutu> Kutular => _kutular.AsReadOnly();

    public int EslenenAdet => _kutular.Count;

    public bool TamamlandiMi => _kutular.Count == KutuAdedi;

    public bool RaporluMu => RaporId is not null;

    public decimal IlacTutari => _kutular.Sum(k => k.BirimFiyat);

    protected ReceteKalemi()
    {
        IlacAdi = null!;
        EtkenMadde = null!;
        Doz = null!;
    }

    internal ReceteKalemi(Guid receteId, int siraNo, string ilacAdi, string etkenMadde, string? atcKodu, string doz, int kutuAdedi, int kullanimSuresiGun, Guid? raporId)
    {
        if (kutuAdedi < 1 || kutuAdedi > EnFazlaKutu)
        {
            throw new ReceteHatasi($"Kutu adedi 1 ile {EnFazlaKutu} arasında olmalı.");
        }
        if (kullanimSuresiGun < 1 || kullanimSuresiGun > EnFazlaKullanimGunu)
        {
            throw new ReceteHatasi($"Kullanım süresi 1 ile {EnFazlaKullanimGunu} gün arasında olmalı.");
        }
        if (raporId == Guid.Empty)
        {
            throw new ReceteHatasi("Rapor kimliği boş olamaz; rapor yoksa boş bırakın.");
        }
        Id = Guid.NewGuid();
        ReceteId = receteId;
        SiraNo = siraNo;
        IlacAdi = Rapor.Zorunlu(ilacAdi, IlacAdiEnFazlaUzunluk, "İlaç adı");
        EtkenMadde = Rapor.Zorunlu(etkenMadde, EtkenMaddeEnFazlaUzunluk, "Etken madde");
        AtcKodu = Rapor.Secimli(atcKodu, AtcKoduEnFazlaUzunluk, "ATC kodu")?.ToUpperInvariant();
        Doz = Rapor.Zorunlu(doz, DozEnFazlaUzunluk, "Doz");
        KutuAdedi = kutuAdedi;
        KullanimSuresiGun = kullanimSuresiGun;
        RaporId = raporId;
    }

    public bool IlacUyarMi(string etkenMadde, string? atcKodu)
    {
        if (AtcKodu is not null && !string.IsNullOrWhiteSpace(atcKodu))
        {
            return string.Equals(AtcKodu, atcKodu.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        return TurkceArama.Katla(EtkenMadde) == TurkceArama.Katla(etkenMadde ?? string.Empty);
    }

    internal EslenenKutu KutuEkle(Guid urunId, Guid karekodKutuId, string urunAdi, string hamKarekod, decimal birimFiyat, DateTime zaman)
    {
        if (TamamlandiMi)
        {
            throw new ReceteHatasi($"{IlacAdi} için reçetedeki {KutuAdedi} kutu zaten okutuldu. Fazla kutu verilemez.");
        }
        var kutu = new EslenenKutu(Id, urunId, karekodKutuId, urunAdi, hamKarekod, birimFiyat, zaman);
        _kutular.Add(kutu);
        return kutu;
    }

    internal bool KutuCikar(Guid eslenenKutuId) => _kutular.RemoveAll(k => k.Id == eslenenKutuId) > 0;

    internal void KatilimPayiAta(decimal tutar)
    {
        if (tutar < 0)
        {
            throw new ReceteHatasi("Katılım payı eksi olamaz.");
        }
        KatilimPayi = decimal.Round(tutar, 2, MidpointRounding.AwayFromZero);
    }
}
