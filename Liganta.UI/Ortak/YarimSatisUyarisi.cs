using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Satislar;
using Microsoft.Extensions.DependencyInjection;

namespace Liganta.UI.Ortak;

public sealed record YarimSatisIptalSonucu(int IptalEdilen, int KartliKalan, int Hatali)
{
    public string Mesaj()
    {
        var parcalar = new List<string>();
        if (IptalEdilen > 0)
        {
            parcalar.Add($"{IptalEdilen} satış iptal edildi, ayrılmış kutular rafa döndü.");
        }
        if (KartliKalan > 0)
        {
            parcalar.Add($"{KartliKalan} satışta kartla ödeme alındığı için iptal edilmedi; önce POS cihazından iade yapın ya da satışa dönüp tamamlayın.");
        }
        if (Hatali > 0)
        {
            parcalar.Add($"{Hatali} satış iptal edilemedi; satışa dönüp ekrandaki uyarıya bakın.");
        }
        return parcalar.Count == 0 ? "İptal edilecek satış yoktu." : string.Join(" ", parcalar);
    }
}

public static class YarimSatisUyarisi
{
    public static bool IptalEdilebilirMi(YarimKalanSatis satis)
    {
        ArgumentNullException.ThrowIfNull(satis);
        return satis.KartlaOdenenTutar <= 0;
    }

    public static async Task<IReadOnlyList<YarimKalanSatis>> GetirAsync(IServiceScopeFactory kapsamlar, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(kapsamlar);
        await using var kapsam = kapsamlar.CreateAsyncScope();
        return await kapsam.ServiceProvider.GetRequiredService<IYarimSatisServisi>().YarimKalanSatislariGetirAsync(iptal);
    }

    public static async Task<YarimSatisIptalSonucu> IptalEtAsync(IServiceProvider hizmetler, IReadOnlyList<YarimKalanSatis> satislar, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(hizmetler);
        ArgumentNullException.ThrowIfNull(satislar);
        var servis = hizmetler.GetRequiredService<ISatisServisi>();
        int iptalEdilen = 0, kartli = 0, hatali = 0;
        foreach (var satis in satislar)
        {
            if (!IptalEdilebilirMi(satis))
            {
                kartli++;
                continue;
            }
            try
            {
                await servis.IptalEtAsync(satis.SatisId, iptal);
                iptalEdilen++;
            }
            catch (SatisHatasi)
            {
                hatali++;
            }
        }
        return new YarimSatisIptalSonucu(iptalEdilen, kartli, hatali);
    }

    public static string MetniHazirla(IReadOnlyList<YarimKalanSatis> satislar, bool iptalSecenegiVar)
    {
        ArgumentNullException.ThrowIfNull(satislar);
        var uyari = YarimKalanSatis.UyariMetni(satislar) ?? string.Empty;
        var secenekler = "Satışa dön: sepeti açıp tamamlarsınız.";
        if (iptalSecenegiVar)
        {
            secenekler += " İptal et: satışlar iptal edilir, ayrılmış kutular rafa döner.";
        }
        secenekler += " Sonra: satışlar açık kalır, satış ekranında hatırlatma görürsünüz.";
        return uyari + "\n\n" + secenekler;
    }

    public static YarimSatisKarari Sor(IWin32Window? sahip, IReadOnlyList<YarimKalanSatis> satislar, string baslangic = "")
    {
        ArgumentNullException.ThrowIfNull(satislar);
        if (satislar.Count == 0)
        {
            return YarimSatisKarari.Sonra;
        }
        var iptalVar = satislar.Any(IptalEdilebilirMi);
        var metin = MetniHazirla(satislar, iptalVar);
        if (baslangic.Length > 0)
        {
            metin = baslangic + "\n\n" + metin;
        }
        var secenekler = new XtraMessageBoxArgs
        {
            Owner = sahip as Form,
            Caption = "Yarım kalan satış",
            Text = metin,
            Buttons = iptalVar ? [DialogResult.Yes, DialogResult.No, DialogResult.Cancel] : [DialogResult.Yes, DialogResult.Cancel],
            Icon = SystemIcons.Warning,
            DefaultButtonIndex = 0
        };
        (DialogResult, string)[] dugmeler = iptalVar
            ? [(DialogResult.Yes, "Satışa dön"), (DialogResult.No, "İptal et"), (DialogResult.Cancel, "Sonra")]
            : [(DialogResult.Yes, "Satışa dön"), (DialogResult.Cancel, "Sonra")];
        secenekler.Showing += (_, e) => MesajDugmeleri.Ayarla(e, dugmeler);
        return XtraMessageBox.Show(secenekler) switch
        {
            DialogResult.Yes => YarimSatisKarari.SatisaDon,
            DialogResult.No => YarimSatisKarari.IptalEt,
            _ => YarimSatisKarari.Sonra
        };
    }
}
