namespace Liganta.UI.Asistan;

public interface IAsistanGorunumu
{
    void BalonEkle(AsistanBalonu balon);

    void BekliyorGoster(bool bekliyor);

    void Temizle();
}
