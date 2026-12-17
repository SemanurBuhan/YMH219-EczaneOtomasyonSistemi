using Liganta.Core.Arayuzler;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.UrunKarti;

public sealed class UrunKartiPenceresi : IUrunKartiPenceresi
{
    private readonly TemaYoneticisi _tema;
    private readonly IUrunKartiServisi _servis;
    private readonly IYetkiDenetleyici _yetki;
    private readonly SemaphoreSlim _veriKilidi;

    public UrunKartiPenceresi(TemaYoneticisi tema, IUrunKartiServisi servis, IYetkiDenetleyici yetki, SemaphoreSlim veriKilidi)
    {
        ArgumentNullException.ThrowIfNull(tema);
        ArgumentNullException.ThrowIfNull(servis);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(veriKilidi);
        _tema = tema;
        _servis = servis;
        _yetki = yetki;
        _veriKilidi = veriKilidi;
    }

    public Guid? Goster(IWin32Window? sahip, Guid? urunId)
    {
        using var form = new UrunKartiFormu(_tema);
        form.SunucuBagla(new UrunKartiSunucusu(form, _servis, _yetki, _veriKilidi, urunId));
        var sonuc = sahip is null ? form.ShowDialog() : form.ShowDialog(sahip);
        return sonuc == DialogResult.OK ? form.KaydedilenUrunId : null;
    }
}
