using Liganta.Core.Kimlik;

namespace Liganta.UI.Ekranlar.Ayarlar;

public interface IKullanicilarGorunumu
{
    void SatirlariGoster(IReadOnlyList<KullaniciSatiri> satirlar, Guid? seciliId);

    void YetkileriGoster(KullaniciSatiri? satir);

    void DugmeleriAyarla(bool parolaSifirlanabilir, bool aktiflestirilebilir, bool silinebilir);

    void BildirimGoster(string mesaj, bool hata);

    void MesgulGoster(bool mesgul);

    bool OnayIste(string metin, string onayMetni);
}

public interface IKullaniciPencereleri
{
    bool KullaniciEkleGoster(IWin32Window? sahip);

    bool ParolaSifirlaGoster(IWin32Window? sahip, KullaniciListeSatiri kullanici);

    bool KendiParolamiDegistirGoster(IWin32Window? sahip);
}
