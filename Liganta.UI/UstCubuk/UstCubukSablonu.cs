using System.Net;
using System.Text;
using Liganta.UI.Tema;

namespace Liganta.UI.UstCubuk;

public static class UstCubukSablonu
{
    public const string TemaDugmesiKimligi = "temaDugmesi";

    public static string Html(IReadOnlyList<DisSistemDurumu> durumlar, TemaPaleti tema, string? kullaniciAdi)
    {
        var html = new StringBuilder();
        html.Append("<div class=\"cubuk\">");
        html.Append("<div class=\"marka\">Liganta</div>");
        html.Append("<div class=\"bosluk\"></div>");
        foreach (var durum in durumlar)
        {
            var sinif = DurumSinifi(durum.Durum);
            html.Append($"<div class=\"rozet {sinif}\"><b>{WebUtility.HtmlEncode(durum.Ad)}</b>  {WebUtility.HtmlEncode(durum.Aciklama)}</div>");
        }
        var dugmeMetni = tema.KaranlikMi ? "Aydınlık mod" : "Karanlık mod";
        html.Append($"<div id=\"{TemaDugmesiKimligi}\" class=\"dugme\">{dugmeMetni}</div>");
        if (!string.IsNullOrWhiteSpace(kullaniciAdi))
        {
            html.Append($"<div class=\"kullanici\">{WebUtility.HtmlEncode(kullaniciAdi)}</div>");
        }
        html.Append("</div>");
        return html.ToString();
    }

    public static string Css(TemaPaleti tema)
    {
        var uygun = tema.Durum(DurumRengi.Uygun);
        var uyari = tema.Durum(DurumRengi.Uyari);
        var risk = tema.Durum(DurumRengi.Risk);
        return $$"""
            .cubuk { display: flex; align-items: center; padding: 0 16px; background-color: {{Onaltilik(tema.Yuzey)}}; border-bottom: 1px solid {{Onaltilik(tema.Cizgi)}}; }
            .marka { font-size: 16px; font-weight: bold; color: {{Onaltilik(tema.Baslik)}}; }
            .bosluk { flex-grow: 1; }
            .rozet { padding: 6px 12px; margin-left: 8px; border-radius: 14px; font-size: 13px; }
            .uygun { background-color: {{Onaltilik(uygun.Zemin)}}; color: {{Onaltilik(uygun.Yazi)}}; }
            .uyari { background-color: {{Onaltilik(uyari.Zemin)}}; color: {{Onaltilik(uyari.Yazi)}}; }
            .risk { background-color: {{Onaltilik(risk.Zemin)}}; color: {{Onaltilik(risk.Yazi)}}; }
            .dugme { padding: 7px 14px; margin-left: 16px; border-radius: 6px; font-size: 13px; color: {{Onaltilik(tema.Metin)}}; background-color: {{Onaltilik(tema.IkinciYuzey)}}; border: 1px solid {{Onaltilik(tema.Cizgi)}}; }
            .dugme:hover { background-color: {{Onaltilik(tema.Cizgi)}}; }
            .kullanici { margin-left: 16px; font-size: 13px; color: {{Onaltilik(tema.IkincilMetin)}}; }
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
