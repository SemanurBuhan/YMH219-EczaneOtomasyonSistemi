using Liganta.Core.Asistan;

namespace Liganta.Core.Arayuzler;

public interface IAsistanAnahtarServisi
{
    bool KayitliMi(AsistanSaglayicisi saglayici);

    void Kaydet(AsistanSaglayicisi saglayici, string? anahtar);

    void Sil(AsistanSaglayicisi saglayici);
}
