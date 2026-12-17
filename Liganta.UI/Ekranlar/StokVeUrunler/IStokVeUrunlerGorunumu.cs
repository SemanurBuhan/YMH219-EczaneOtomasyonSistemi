namespace Liganta.UI.Ekranlar.StokVeUrunler;

public interface IStokVeUrunlerGorunumu
{
    void YukleniyorGoster(bool yukleniyor);

    void SatirlariGoster(IReadOnlyList<UrunSatiri> satirlar);

    void HataGoster(string mesaj);
}
