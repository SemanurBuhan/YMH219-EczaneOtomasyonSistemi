using Liganta.Core.DisaAktarma;

namespace Liganta.Core.Arayuzler;

public interface IVeriDisaAktarmaServisi
{
    Task<VeriDisaAktarimOzeti> TumVeriyiAktarAsync(Stream hedef, CancellationToken iptal = default);
}
