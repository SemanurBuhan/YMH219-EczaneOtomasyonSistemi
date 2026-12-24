using Liganta.Core.Stok;

namespace Liganta.Core.Its;

public enum DeaktivasyonNedeni
{
    MiadiGecti = 0,
    Kirildi = 1,
    Kayip = 2,
    Diger = 3
}

public class Deaktivasyon
{
    public const int AciklamaEnFazlaUzunluk = 300;

    public Guid Id { get; private set; }

    public Guid KarekodKutuId { get; private set; }

    public DeaktivasyonNedeni Neden { get; private set; }

    public string? Aciklama { get; private set; }

    public DateTime Zaman { get; private set; }

    public Guid KullaniciId { get; private set; }

    protected Deaktivasyon()
    {
    }

    public Deaktivasyon(KarekodKutu kutu, DeaktivasyonNedeni neden, string? aciklama, DateTime zaman, Guid kullaniciId)
    {
        ArgumentNullException.ThrowIfNull(kutu);
        Id = Guid.NewGuid();
        KarekodKutuId = kutu.Id;
        Neden = neden;
        Aciklama = AciklamaDogrula(neden, aciklama);
        Zaman = zaman;
        KullaniciId = kullaniciId;
    }

    public static string NedenAdi(DeaktivasyonNedeni neden) => neden switch
    {
        DeaktivasyonNedeni.MiadiGecti => "Miadı geçti",
        DeaktivasyonNedeni.Kirildi => "Kırıldı ya da hasar gördü",
        DeaktivasyonNedeni.Kayip => "Kayıp ya da çalıntı",
        DeaktivasyonNedeni.Diger => "Diğer",
        _ => throw new ArgumentOutOfRangeException(nameof(neden), neden, "Tanımsız deaktivasyon nedeni.")
    };

    public static IReadOnlyList<DeaktivasyonNedeni> SecilebilirNedenler(DateOnly sonKullanmaTarihi, DateOnly bugun) =>
        Enum.GetValues<DeaktivasyonNedeni>().Where(n => n != DeaktivasyonNedeni.MiadiGecti || sonKullanmaTarihi < bugun).ToList();

    public static string? AciklamaDogrula(DeaktivasyonNedeni neden, string? aciklama)
    {
        _ = NedenAdi(neden);
        var temiz = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();
        if (temiz is { Length: > AciklamaEnFazlaUzunluk })
        {
            throw new ArgumentException($"Açıklama en fazla {AciklamaEnFazlaUzunluk} karakter olabilir.");
        }
        if (neden == DeaktivasyonNedeni.Diger && temiz is null)
        {
            throw new ArgumentException("Neden olarak Diğer seçildiğinde açıklama yazılmalıdır.");
        }
        return temiz;
    }
}
