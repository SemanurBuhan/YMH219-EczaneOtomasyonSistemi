namespace Liganta.UI.Tema;

public enum DurumRengi
{
    Uygun,
    Uyari,
    Risk,
    Bilgi
}

public readonly record struct DurumRenkCifti(Color Zemin, Color Yazi);
