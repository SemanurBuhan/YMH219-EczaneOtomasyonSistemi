using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Denetim;

public interface IDenetimKaydiGorunumu
{
    void YukleniyorGoster(bool yukleniyor);

    void FiltreleriHazirla(DateOnly ilkGun, DateOnly sonGun, IReadOnlyList<string> kullanicilar, IReadOnlyList<IslemSecenegi> islemler);

    void KayitlariGoster(IReadOnlyList<DenetimSatiri> satirlar);

    void MesajGoster(string mesaj, DurumRengi renk);

    void BozukKaydiIsaretle(Guid? kayitId);

    void ListeleDugmesiniAyarla(bool etkin);
}
