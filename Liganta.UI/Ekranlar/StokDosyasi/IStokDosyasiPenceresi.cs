using Liganta.Core.Isler;
using Liganta.Core.StokDosyasi;

namespace Liganta.UI.Ekranlar.StokDosyasi;

public interface IStokDosyasiPenceresi
{
    StokDosyasiSonucu? Goster(IWin32Window? sahip, IsTakipcisi isler);
}
