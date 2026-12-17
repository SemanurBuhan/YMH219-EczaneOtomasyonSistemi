namespace Liganta.UI.Ekranlar.Giris;

public interface IGirisGorunumu
{
    void MesgulGoster(bool mesgul);

    void HataGoster(string mesaj);

    void HatayiTemizle();

    void ParolayiTemizle();

    void ParolayaOdaklan();

    void KullaniciAdinaOdaklan();
}
