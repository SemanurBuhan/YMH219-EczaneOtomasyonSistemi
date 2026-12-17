using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Sayim;

public interface IStokSayimiGorunumu
{
    void YukleniyorGoster(bool yukleniyor);

    void SatirlariGoster(IReadOnlyList<SayimSatiriGorunumu> satirlar);

    void SatirlariYenile();

    void SatiriSec(SayimSatiriGorunumu satir);

    void OzetGoster(SayimOzeti ozet);

    void MesajGoster(string mesaj, DurumRengi renk);

    void EylemleriAyarla(bool baslatilabilir, bool uygulanabilir, bool duzenlenebilir);

    bool OnayIste(string metin, string onayMetni);

    void OkutmayiTemizle();

    void OkutmayaOdaklan();
}
