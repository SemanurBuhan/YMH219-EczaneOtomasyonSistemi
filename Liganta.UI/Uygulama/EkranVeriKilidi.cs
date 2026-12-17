namespace Liganta.UI.Uygulama;

public sealed class EkranVeriKilidi : IDisposable
{
    public SemaphoreSlim Kilit { get; } = new(1, 1);

    public void Dispose() => Kilit.Dispose();
}
