using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Giris;

public interface IGirisGorunumu
{
    void MesgulGoster(bool mesgul);

    void HataGoster(string mesaj);

    void HatayiTemizle();

    void ParolayiTemizle();

    void ParolayaOdaklan();

    void KullaniciAdinaOdaklan();

    void EczaneGoster(string eczaneMetni);

    void SolPaneliGoster(string selam, string isSayisiMetni, IReadOnlyList<string> maddeler);

    void KutucuklariGoster(IReadOnlyList<GirisKutucugu> kutucuklar);

    void KurulumuGoster();

    void SecimiGoster();

    void GirisiGoster(string altBaslik);

    void OrnekVeriDurumuGoster(string mesaj, bool mesgul, bool hata);

    void KurulumHatalariniTemizle();

    void KurulumHatasiGoster(string alan, string mesaj);

    void KurulumMesgulGoster(bool mesgul);
}
