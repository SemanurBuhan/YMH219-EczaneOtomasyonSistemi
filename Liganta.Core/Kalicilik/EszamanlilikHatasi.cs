namespace Liganta.Core.Kalicilik;

public sealed class EszamanlilikHatasi : KayitCakismasiHatasi
{
    public const string VarsayilanMesaj = "Bu kayıt siz çalışırken başka bir ekranda değiştirildi. Ekranı yenileyip yeniden deneyin.";

    public EszamanlilikHatasi(Exception? icHata = null)
        : base(VarsayilanMesaj, icHata)
    {
    }
}
