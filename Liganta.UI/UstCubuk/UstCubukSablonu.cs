using System.Net;
using System.Text;
using Liganta.UI.Tema;

namespace Liganta.UI.UstCubuk;

public static class UstCubukSablonu
{
    public const string TemaDugmesiKimligi = "temaDugmesi";

    public const int SagBosluk = 3 * 46 + 16;

    public const string AySimgesi = "ay";
    public const string GunesSimgesi = "gunes";

    private const string SimgeBaslangic = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"{0}\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">";

    public static string Html(IReadOnlyList<DisSistemDurumu> durumlar, TemaPaleti tema)
    {
        var html = new StringBuilder();
        html.Append("<div class=\"cubuk\">");
        html.Append("<div class=\"bosluk\"></div>");
        foreach (var durum in durumlar)
        {
            var sinif = DurumSinifi(durum.Durum);
            html.Append($"<div class=\"rozet {sinif}\"><div class=\"nokta {sinif}n\"></div><div>{WebUtility.HtmlEncode(durum.Ad)} {WebUtility.HtmlEncode(durum.Aciklama)}</div></div>");
        }
        var simge = tema.KaranlikMi ? GunesSimgesi : AySimgesi;
        html.Append($"<div id=\"{TemaDugmesiKimligi}\" class=\"dugme\"><img src=\"{simge}\" /></div>");
        html.Append("</div>");
        return html.ToString();
    }

    public static IReadOnlyDictionary<string, string> Simgeler(TemaPaleti tema)
    {
        var renk = Onaltilik(tema.Metin);
        var baslangic = string.Format(SimgeBaslangic, renk);
        return new Dictionary<string, string>
        {
            [AySimgesi] = baslangic + "<path d=\"M20 14.5A8 8 0 0 1 9.5 4a8 8 0 1 0 10.5 10.5z\"/></svg>",
            [GunesSimgesi] = baslangic + "<circle cx=\"12\" cy=\"12\" r=\"4\"/><path d=\"M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4\"/></svg>"
        };
    }

    public static string Css(TemaPaleti tema)
    {
        var uygun = tema.Durum(DurumRengi.Uygun);
        var uyari = tema.Durum(DurumRengi.Uyari);
        var risk = tema.Durum(DurumRengi.Risk);
        var ustunde = tema.KaranlikMi ? "#2A3130" : "#F1F4F2";
        return $$"""
            .cubuk { display: flex; align-items: center; height: 100%; padding: 0 {{SagBosluk}}px 0 32px; background-color: {{Onaltilik(tema.Yuzey)}}; border-bottom: 1px solid {{Onaltilik(tema.Cizgi)}}; }
            .bosluk { flex-grow: 1; }
            .rozet { display: flex; align-items: center; flex-shrink: 0; white-space: nowrap; height: 30px; padding: 0 10px; margin-left: 8px; border-radius: 15px; font-size: 13.5px; }
            .rozet div { white-space: nowrap; }
            .nokta { width: 8px; height: 8px; margin-right: 7px; border-radius: 4px; }
            .uygun { background-color: {{Onaltilik(uygun.Zemin)}}; color: {{Onaltilik(uygun.Yazi)}}; }
            .uyari { background-color: {{Onaltilik(uyari.Zemin)}}; color: {{Onaltilik(uyari.Yazi)}}; font-weight: bold; }
            .risk { background-color: {{Onaltilik(risk.Zemin)}}; color: {{Onaltilik(risk.Yazi)}}; font-weight: bold; }
            .uygunn { background-color: {{Onaltilik(uygun.Yazi)}}; }
            .uyarin { background-color: {{Onaltilik(uyari.Yazi)}}; }
            .riskn { background-color: {{Onaltilik(risk.Yazi)}}; }
            .dugme { display: flex; align-items: center; justify-content: center; width: 44px; height: 44px; margin-left: 16px; border-radius: 10px; background-color: {{Onaltilik(tema.Yuzey)}}; border: 1px solid {{Onaltilik(tema.Cizgi)}}; }
            .dugme:hover { background-color: {{ustunde}}; }
            .dugme img { width: 19px; height: 19px; }
            """;
    }

    public static string DurumSinifi(BaglantiDurumu durum) => durum switch
    {
        BaglantiDurumu.Bagli => "uygun",
        BaglantiDurumu.Kuyrukta => "uyari",
        _ => "risk"
    };

    private static string Onaltilik(Color renk) => $"#{renk.R:X2}{renk.G:X2}{renk.B:X2}";
}
