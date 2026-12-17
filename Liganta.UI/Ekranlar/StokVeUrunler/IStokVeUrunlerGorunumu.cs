namespace Liganta.UI.Ekranlar.StokVeUrunler;

public interface IStokVeUrunlerGorunumu
{
    void YukleniyorGoster(bool yukleniyor);

    void SatirlariGoster(IReadOnlyList<UrunSatiri> satirlar, int toplamUrunSayisi);

    void HataGoster(string mesaj);

    void PartileriGoster(string urunAdi, IReadOnlyList<PartiSatiri> partiler);

    void PartiPaneliniTemizle();
}
