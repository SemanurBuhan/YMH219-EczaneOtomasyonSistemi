using Liganta.Core.Receteler;
using Liganta.Core.Sut;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ReceteKarsilama;

public interface IReceteKarsilamaGorunumu
{
    void ReceteyiGoster(ReceteEkranVerisi? veri);

    void KontrolSonucunuGoster(ReceteKontrolSonucu? sonuc, bool kontrolEdiliyor, string? hata);

    void MesajGoster(string mesaj, DurumRengi renk);

    void MesajiTemizle();

    void BekleniyorGoster(bool bekleniyor, string? aciklama, bool vazgecilebilir);

    void GidenKutusuOzetiniGoster(int bekleyen, int reddedilen, int yarimKalan);

    void YukleniyorGoster(string? baslik, string? aciklama);

    void SorguyuBitir(Guid? receteId);

    void OkutmayiTemizle();

    void OkutmayaOdaklan();

    Guid? HastaSec(IReadOnlyList<HastaSecenegi> adaylar);

    ElleReceteGirdisi? ElleReceteIste(string? eReceteNo, IReadOnlyList<HastaSecenegi> hastalar, DateOnly bugun, bool medulaYok);

    Guid? ReceteSec(string baslik, string aciklama, IReadOnlyList<ReceteListeSatiri> satirlar, string? acmaMetni);

    bool OnayIste(string metin, string onayMetni);
}
