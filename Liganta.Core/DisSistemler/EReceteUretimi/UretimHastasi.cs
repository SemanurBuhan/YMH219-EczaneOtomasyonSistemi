namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed record UretimHastasi(Guid Id, string AdSoyad, string? TcKimlikNo, DateOnly? DogumTarihi = null, HastaCinsiyeti? Cinsiyet = null)
{
    public int? Yas(DateOnly bugun)
    {
        if (DogumTarihi is not { } dogum)
        {
            return null;
        }
        var yas = bugun.Year - dogum.Year;
        return dogum.AddYears(yas) > bugun ? yas - 1 : yas;
    }

    public bool CocukMu(DateOnly bugun) => Yas(bugun) is < ReceteBolumu.YetiskinYasi;
}
