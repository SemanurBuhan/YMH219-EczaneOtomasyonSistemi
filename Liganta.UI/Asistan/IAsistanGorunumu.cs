namespace Liganta.UI.Asistan;

public interface IAsistanGorunumu
{
    bool AcikMi { get; }

    void BalonEkle(AsistanBalonu balon);

    void BekliyorGoster(bool bekliyor);

    void DusunuyorGoster(bool dusunuyor);

    Task AkisiBekle();

    void Temizle();
}
