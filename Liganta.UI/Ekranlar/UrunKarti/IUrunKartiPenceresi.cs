namespace Liganta.UI.Ekranlar.UrunKarti;

public interface IUrunKartiPenceresi
{
    Guid? Goster(IWin32Window? sahip, Guid? urunId);
}
