namespace Liganta.UI.Ekranlar.Ayarlar;

public interface IParolaGorunumu : IIslemPenceresiGorunumu
{
    string EskiParola { get; }

    string YeniParola { get; }

    string YeniParolaTekrar { get; }
}
