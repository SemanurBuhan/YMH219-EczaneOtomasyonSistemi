namespace Liganta.UI.Ekranlar.Ayarlar;

public interface IIslemPenceresiGorunumu
{
    void HatalariTemizle();

    void HataGoster(string alan, string mesaj);

    void MesgulGoster(bool mesgul);

    void Kapat();
}
