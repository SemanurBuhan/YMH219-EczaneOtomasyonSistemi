namespace Liganta.Core.Fiyatlar;

public sealed record FiyatListesiOkumaSonucu(
    IReadOnlyList<FiyatListesiSatiri> Satirlar,
    IReadOnlyList<FiyatListesiOkumaHatasi> Hatalar)
{
    public bool HataVarMi => Hatalar.Count > 0;
}
