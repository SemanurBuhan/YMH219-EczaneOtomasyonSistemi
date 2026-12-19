using Liganta.Core.Fiyatlar;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.FiyatOnayi;

public interface IFiyatOnayiGorunumu
{
    void YukleniyorGoster(bool yukleniyor);

    void MetniGoster(string metin);

    void DegisenleriGoster(IReadOnlyList<FiyatDegisiklikSatiri> satirlar);

    void BulunamayanlariGoster(IReadOnlyList<BulunamayanUrunSatiri> satirlar);

    void OkumaHatalariniGoster(IReadOnlyList<FiyatListesiOkumaHatasi> hatalar);

    void SecimiYenile();

    void SecimOzetiniGoster(int seciliSayisi, int toplamSayisi);

    void MesajGoster(string mesaj, DurumRengi renk);

    void EylemleriAyarla(bool mesgul, bool onaylanabilir);

    bool OnayIste(string metin, string onayMetni);
}
