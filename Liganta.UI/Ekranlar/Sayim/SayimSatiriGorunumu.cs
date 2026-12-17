using Liganta.Core.Sayim;

namespace Liganta.UI.Ekranlar.Sayim;

public sealed class SayimSatiriGorunumu
{
    private readonly SayimSatiri _satir;

    public SayimSatiriGorunumu(SayimSatiri satir)
    {
        ArgumentNullException.ThrowIfNull(satir);
        _satir = satir;
    }

    public string UrunAdi => _satir.UrunAdi;

    public string Barkod => _satir.Barkod ?? string.Empty;

    public string Gtin14 => _satir.Barkod?.PadLeft(14, '0') ?? string.Empty;

    public string PartiNo => _satir.PartiNo;

    public DateTime SonKullanmaTarihi => _satir.SonKullanmaTarihi.ToDateTime(TimeOnly.MinValue);

    public int SistemMiktari => _satir.SistemMiktari;

    public int? SayilanMiktar
    {
        get => _satir.SayilanMiktar;
        set
        {
            if (value is null)
            {
                _satir.SayimiTemizle();
            }
            else if (value.Value >= 0)
            {
                _satir.Say(value.Value);
            }
        }
    }

    public int? Fark => _satir.SayildiMi ? _satir.Fark : null;

    public decimal? TutarFarki => _satir.SayildiMi ? _satir.TutarFarki : null;
}
