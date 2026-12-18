using System.Globalization;
using System.Runtime.CompilerServices;

namespace Liganta.Tests;

internal static class TestKulturu
{
    public const string OrtamDegiskeni = "LIGANTA_TEST_KULTUR";

    [ModuleInitializer]
    internal static void Kur()
    {
        var ad = Environment.GetEnvironmentVariable(OrtamDegiskeni);
        if (string.IsNullOrWhiteSpace(ad))
        {
            return;
        }
        var kultur = CultureInfo.GetCultureInfo(ad);
        CultureInfo.DefaultThreadCurrentCulture = kultur;
        CultureInfo.DefaultThreadCurrentUICulture = kultur;
        CultureInfo.CurrentCulture = kultur;
        CultureInfo.CurrentUICulture = kultur;
    }
}
