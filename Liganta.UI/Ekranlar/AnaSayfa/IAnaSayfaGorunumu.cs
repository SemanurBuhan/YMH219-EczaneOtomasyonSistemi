using Liganta.Core.AnaSayfa;

namespace Liganta.UI.Ekranlar.AnaSayfa;

public interface IAnaSayfaGorunumu
{
    void SelamGoster(string selam, string tarihMetni);

    void KartlariGoster(StokOzeti stok, GunSatisi? satis);

    void BaslangiciGoster(IReadOnlyList<BaslangicAdimi> adimlar);

    void IsleriGoster(IReadOnlyList<IlgilenilecekIs> isler);

    void HataGoster(string mesaj);
}
