using System.Reflection;
using Liganta.Core.Gunluk;
using Liganta.Core.Kurulum;
using Liganta.Data.YerelSunucu;

namespace Liganta.UI.Kurulum;

public sealed class CalismaOrtami
{
    public const string TekKopyaAdi = "Liganta-Kurulu";

    public const string SunucuyuDurdurArgumani = "--sunucuyu-durdur";

    private const string KuruluIsareti = "Liganta.Kurulu";

    private CalismaOrtami(bool kuruluMu, string veriKoku)
    {
        KuruluMu = kuruluMu;
        VeriKoku = veriKoku;
        Sirlar = new SirDeposu(Path.Combine(veriKoku, kuruluMu ? "sirlar.dat" : "gelistirme-sirlar.dat"), new WindowsSirKoruyucu());
        Sunucu = kuruluMu
            ? new YerelPostgreSql(new YerelSunucuAyarlari(
                Path.Combine(AppContext.BaseDirectory, "pgsql"),
                Path.Combine(veriKoku, "veritabani"),
                Path.Combine(HataGunlugu.VarsayilanKlasor(), "veritabani.log")))
            : null;
    }

    public static CalismaOrtami Simdiki { get; } = new(
        Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Any(a => a.Key == KuruluIsareti && a.Value == "true"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Liganta"));

    public bool KuruluMu { get; }

    public string VeriKoku { get; }

    public string DenetimOzetleriYolu => Path.Combine(VeriKoku, KuruluMu ? "denetim-ozetleri.txt" : "gelistirme-denetim-ozetleri.txt");

    public SirDeposu Sirlar { get; }

    public YerelPostgreSql? Sunucu { get; }

    public async Task<Ayarlar> AyarlariHazirlaAsync(IProgress<string>? ilerleme, CancellationToken iptal = default)
    {
        if (Sunucu is null)
        {
            return new Ayarlar(Sirlar);
        }
        Sirlar.GetirYaDaUret(SirDeposu.TcAnahtari);
        var baglanti = await Sunucu.BaslatAsync(Sirlar.GetirYaDaUret(SirDeposu.VeritabaniParolasi), ilerleme, iptal);
        return new Ayarlar(Sirlar, baglanti);
    }
}
