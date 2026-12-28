namespace Liganta.Core.Sut.Takip;

public sealed class SutDuyuruHabercisi
{
    public event EventHandler? Degisti;

    public void Bildir() => Degisti?.Invoke(this, EventArgs.Empty);
}
