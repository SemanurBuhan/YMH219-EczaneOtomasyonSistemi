using Liganta.Core.DisaAktarma;

namespace Liganta.Core.Arayuzler;

public interface ITumVeriYazici
{
    Task<VeriDisaAktarimOzeti> ZipYazAsync(Stream hedef, CancellationToken iptal = default);
}
