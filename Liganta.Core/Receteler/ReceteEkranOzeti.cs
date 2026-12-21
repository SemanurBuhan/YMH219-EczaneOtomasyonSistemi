using System.Text.RegularExpressions;

namespace Liganta.Core.Receteler;

public sealed partial record ReceteEkranOzeti(
    Guid ReceteId,
    string EReceteNo,
    ReceteDurumu Durum,
    ReceteAdimi Adim,
    IReadOnlyList<ReceteEkranSatiri> Satirlar,
    decimal ReceteBasiPay,
    decimal HastaToplami,
    decimal KurumToplami,
    string DurumMetni)
{
    public bool OkutmaAcikMi => Durum == ReceteDurumu.Taslak;

    public bool GonderilebilirMi => Durum == ReceteDurumu.Taslak && Satirlar.Count > 0 && Satirlar.All(s => s.TamamlandiMi);

    public bool OdemeyeHazirMi => Adim == ReceteAdimi.Odeme;

    public static ReceteEkranOzeti Olustur(Recete recete)
    {
        ArgumentNullException.ThrowIfNull(recete);
        var satirlar = recete.Kalemler
            .OrderBy(k => k.SiraNo)
            .Select(k => new ReceteEkranSatiri(
                k.Id,
                k.IlacAdi,
                KullanimMetni(k.EtkenMadde, k.Doz, k.KullanimSuresiGun),
                k.KutuAdedi,
                k.EslenenAdet,
                k.RaporluMu,
                k.IlacTutari,
                k.KatilimPayi,
                Math.Max(0, k.IlacTutari - k.KatilimPayi),
                k.Kutular.Select(kutu => kutu.UrunAdi).Distinct().ToList()))
            .ToList();
        return new ReceteEkranOzeti(
            recete.Id,
            recete.EReceteNo,
            recete.Durum,
            AdimBul(recete),
            satirlar,
            recete.ReceteKatilimPayi,
            recete.ToplamKatilimPayi,
            recete.KurumPayi,
            DurumMetniBul(recete));
    }

    public static ReceteAdimi AdimBul(Recete recete)
    {
        ArgumentNullException.ThrowIfNull(recete);
        if (recete.SatisId is not null)
        {
            return ReceteAdimi.Tamamlandi;
        }
        return recete.Durum switch
        {
            ReceteDurumu.Taslak when recete.TumKalemlerEslendiMi => ReceteAdimi.KontrolEt,
            ReceteDurumu.Taslak => ReceteAdimi.KarekodlariOkut,
            ReceteDurumu.GidenKutusunda or ReceteDurumu.Karsilandi => ReceteAdimi.Odeme,
            _ => ReceteAdimi.MedulayaGonder
        };
    }

    public static string KullanimMetni(string etkenMadde, string doz, int gun)
    {
        var eslesme = DozBicimi().Match(doz ?? string.Empty);
        var kullanim = eslesme.Success
            ? $"günde {eslesme.Groups[1].Value} kez {eslesme.Groups[2].Value}"
            : (doz ?? string.Empty).Trim();
        return $"{etkenMadde}, {kullanim}, {gun} gün";
    }

    private static string DurumMetniBul(Recete recete) => recete.Durum switch
    {
        ReceteDurumu.Taslak when recete.TumKalemlerEslendiMi => "Bütün kutular okutuldu; MEDULA'ya gönderebilirsiniz.",
        ReceteDurumu.Taslak => $"{recete.Kalemler.Sum(k => Math.Max(0, k.KutuAdedi - k.EslenenAdet))} kutu daha okutulmalı.",
        ReceteDurumu.GidenKutusunda when recete.SatisId is null => "MEDULA'ya gönderilmeyi bekliyor (giden kutusunda); ödemesini alabilirsiniz.",
        ReceteDurumu.GidenKutusunda => "Ödemesi satışa bağlandı; MEDULA'ya gönderilmeyi bekliyor (giden kutusunda).",
        ReceteDurumu.Karsilandi when recete.SatisId is null => $"Provizyon alındı ({recete.ProvizyonNo}); ödemesini alın.",
        ReceteDurumu.Karsilandi => $"Karşılandı, provizyon {recete.ProvizyonNo}; ödemesi satışa bağlandı.",
        ReceteDurumu.Reddedildi => $"MEDULA reddetti: {recete.RetNedeni}",
        ReceteDurumu.IptalEdildi => "Reçete iptal edildi.",
        _ => string.Empty
    };

    [GeneratedRegex(@"^\s*(\d+)\s*[xX×]\s*(\d+)\s*$")]
    private static partial Regex DozBicimi();
}

public sealed record ReceteEkranSatiri(
    Guid KalemId,
    string IlacAdi,
    string Kullanim,
    int KutuAdedi,
    int EslenenAdet,
    bool RaporluMu,
    decimal IlacTutari,
    decimal HastaOder,
    decimal KurumOder,
    IReadOnlyList<string> VerilenUrunler)
{
    public bool TamamlandiMi => EslenenAdet >= KutuAdedi;

    public string KarekodDurumu => TamamlandiMi
        ? "Okutuldu"
        : EslenenAdet > 0 ? $"{EslenenAdet}/{KutuAdedi} okutuldu" : "Okutulmadı";

    public string GorunenAd => VerilenUrunler.Count == 0 || VerilenUrunler.All(u => u == IlacAdi)
        ? IlacAdi
        : $"{IlacAdi} → {string.Join(", ", VerilenUrunler)}";
}
