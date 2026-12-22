namespace Liganta.Core.DisSistemler.EReceteUretimi;

public sealed record UretilenEReceteler(EReceteBilgisi Ana, IReadOnlyList<EReceteBilgisi> Kardesler)
{
    public IEnumerable<EReceteBilgisi> Tumu => Kardesler.Prepend(Ana);
}
