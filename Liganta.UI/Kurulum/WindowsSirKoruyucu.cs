using System.Security.Cryptography;
using System.Text;
using Liganta.Core.Arayuzler;

namespace Liganta.UI.Kurulum;

public sealed class WindowsSirKoruyucu : ISirKoruyucu
{
    private static readonly byte[] Ek = Encoding.UTF8.GetBytes("Liganta.Sirlar.1");

    public byte[] Koru(byte[] acik) => ProtectedData.Protect(acik, Ek, DataProtectionScope.CurrentUser);

    public byte[] Coz(byte[] korunan) => ProtectedData.Unprotect(korunan, Ek, DataProtectionScope.CurrentUser);
}
