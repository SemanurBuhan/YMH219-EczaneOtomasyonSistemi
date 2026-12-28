using Liganta.Core.DisSistemler;

namespace Liganta.Core.Arayuzler;

public interface IBaglantiKaynagi
{
    IReadOnlyList<BaglantiBilgisi> Baglantilar { get; }
}
