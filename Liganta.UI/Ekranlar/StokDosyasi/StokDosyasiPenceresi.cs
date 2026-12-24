using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.StokDosyasi;
using Liganta.UI.Tema;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ekranlar.StokDosyasi;

public sealed class StokDosyasiPenceresi : IStokDosyasiPenceresi
{
    private readonly IServiceScopeFactory _kapsamlar;
    private readonly TemaYoneticisi _tema;

    public StokDosyasiPenceresi(IServiceScopeFactory kapsamlar, TemaYoneticisi tema)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        ArgumentNullException.ThrowIfNull(tema);
        _kapsamlar = kapsamlar;
        _tema = tema;
    }

    public StokDosyasiSonucu? Goster(IWin32Window? sahip, IsTakipcisi isler)
    {
        ArgumentNullException.ThrowIfNull(isler);
        using var kapsam = _kapsamlar.CreateScope();
        using var form = new StokDosyasiFormu(_tema, isler, kapsam.ServiceProvider.GetRequiredService<IStokDosyasiServisi>());
        return form.ShowDialog(sahip) == DialogResult.OK ? form.Sonuc : null;
    }
}
