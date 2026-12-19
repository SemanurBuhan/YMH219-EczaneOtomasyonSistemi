using System.Xml.Linq;

namespace Liganta.Tests.Arayuz;

public sealed class PencereAdiTestleri
{
    private static string Kok()
    {
        var kok = new DirectoryInfo(AppContext.BaseDirectory);
        while (kok is not null && !File.Exists(Path.Combine(kok.FullName, "Liganta.sln")))
        {
            kok = kok.Parent;
        }
        Assert.NotNull(kok);
        return kok.FullName;
    }

    [Fact]
    public void Ana_Pencerenin_Adi_Liganta_Gorev_Cubugu_Ve_Alt_Tab_Bu_Adi_Gosterir()
    {
        var tasarim = File.ReadAllText(Path.Combine(Kok(), "Liganta.UI", "AnaPencere.Designer.cs"));

        Assert.Contains("Text = \"Liganta\";", tasarim);
        Assert.DoesNotContain("ShowInTaskbar = false", tasarim);
    }

    [Theory]
    [InlineData("AssemblyTitle")]
    [InlineData("Product")]
    [InlineData("Company")]
    public void Programin_Gorev_Cubugunda_Gorunen_Adi_Liganta(string ozellik)
    {
        var proje = XDocument.Load(Path.Combine(Kok(), "Liganta.UI", "Liganta.UI.csproj"));

        Assert.Equal("Liganta", proje.Descendants(ozellik).Single().Value);
    }
}
