using Liganta.Core.Fiyatlar;

namespace Liganta.UI.Ekranlar.FiyatOnayi;

public sealed class FiyatDegisiklikSatiri
{
    public FiyatDegisiklikSatiri(FiyatDegisikligi degisiklik)
    {
        ArgumentNullException.ThrowIfNull(degisiklik);
        Degisiklik = degisiklik;
        Secili = true;
    }

    public FiyatDegisikligi Degisiklik { get; }

    public bool Secili { get; set; }

    public string UrunAdi => Degisiklik.UrunAdi;

    public string Barkod => Degisiklik.Barkod.Deger;

    public decimal EskiFiyat => Degisiklik.EskiFiyat;

    public decimal YeniFiyat => Degisiklik.YeniFiyat;

    public decimal Fark => Degisiklik.Fark;

    public decimal? YuzdeDegisim => Degisiklik.YuzdeDegisim;

    public bool ArtisMi => Degisiklik.ArtisMi;
}
