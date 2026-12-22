using Liganta.Core.Sut.Etkilesimler;

namespace Liganta.Core.Sut;

public sealed record KontrolKarti(KontrolDurumu Durum, string Baslik, string Metin, string? Kaynak);

public sealed class KontrolPaneliIcerigi
{
    public const string OrnekKuralNotu = "SUT kuralları ve etkileşim listesi örnek kuraldır; gerçek kullanımdan önce güncel SUT ile doğrulanır.";

    private KontrolPaneliIcerigi(KontrolDurumu durum, int sorunSayisi, IReadOnlyList<KontrolKarti> kartlar)
    {
        Durum = durum;
        SorunSayisi = sorunSayisi;
        Kartlar = kartlar;
    }

    public KontrolDurumu Durum { get; }

    public int SorunSayisi { get; }

    public IReadOnlyList<KontrolKarti> Kartlar { get; }

    public string RozetMetni => SorunSayisi == 0 ? "✓" : SorunSayisi > 9 ? "9+" : SorunSayisi.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public string OzetMetni => SorunSayisi == 0 ? "Sorun bulunmadı" : $"{SorunSayisi} konu var";

    public static KontrolPaneliIcerigi Olustur(ReceteKontrolSonucu sonuc)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        var kartlar = new List<KontrolKarti>();
        foreach (var kalem in sonuc.Kalemler)
        {
            var ad = KontrolEtiketi.KisaAd(kalem.IlacAdi);
            kartlar.AddRange(kalem.Sorunlar.Select(b => new KontrolKarti(b.Durum, $"{ad}: {KontrolEtiketi.Etiket(b)}", b.Gerekce, KaynakMetni(b.OrnekKural, b.KuralKodu, b.Kaynak))));
        }
        var ilacIlac = sonuc.Kalemler
            .SelectMany(k => k.Etkilesimler.Where(e => e.Tur == EtkilesimTuru.IlacIlac).Select(e => (Kalem: k, Bulgu: e)))
            .DistinctBy(x => (x.Bulgu.Kod, CiftAnahtari(x.Kalem.IlacAdi, x.Bulgu.KarsiTaraf)))
            .ToList();
        if (ilacIlac.Count == 0 && sonuc.Kalemler.Count > 0)
        {
            kartlar.Add(new KontrolKarti(KontrolDurumu.Uygun, "İlaç etkileşimi yok",
                sonuc.Kalemler.Count == 1
                    ? $"İlaç, hastanın son {SutKontrolBaglami.GecmisGunSayisi} günde aldıklarıyla karşılaştırıldı."
                    : $"{sonuc.Kalemler.Count} ilaç birbiriyle ve hastanın son {SutKontrolBaglami.GecmisGunSayisi} günde aldıklarıyla karşılaştırıldı.", null));
        }
        kartlar.AddRange(ilacIlac.Select(x => new KontrolKarti(x.Bulgu.Durum,
            $"Etkileşim: {KontrolEtiketi.KisaAd(x.Kalem.IlacAdi)} ve {KontrolEtiketi.KisaAd(x.Bulgu.KarsiTaraf)}", x.Bulgu.Gerekce, KaynakMetni(x.Bulgu.OrnekKural, x.Bulgu.Kod, x.Bulgu.Kaynak))));
        foreach (var kalem in sonuc.Kalemler)
        {
            kartlar.AddRange(kalem.Etkilesimler.Where(e => e.Tur == EtkilesimTuru.IlacBesin).Select(e => new KontrolKarti(e.Durum,
                $"Besin uyarısı: {KontrolEtiketi.KisaAd(kalem.IlacAdi)} ve {e.KarsiTaraf.ToLowerInvariant()}", e.Gerekce + " Teslim ederken hastaya söyleyin.", KaynakMetni(e.OrnekKural, e.Kod, e.Kaynak))));
        }
        var uygunlar = sonuc.Kalemler.Where(k => k.Bulgular.Count > 0 && k.SutDurumu == KontrolDurumu.Uygun).Select(k => KontrolEtiketi.KisaAd(k.IlacAdi)).ToList();
        if (uygunlar.Count > 0)
        {
            kartlar.Add(new KontrolKarti(KontrolDurumu.Uygun, "SUT kontrolünden geçti", string.Join(", ", uygunlar), null));
        }
        var kuralsizlar = sonuc.Kalemler.Where(k => k.Bulgular.Count == 0).Select(k => KontrolEtiketi.KisaAd(k.IlacAdi)).ToList();
        if (kuralsizlar.Count > 0)
        {
            kartlar.Add(new KontrolKarti(KontrolDurumu.Uygun, "Örnek kural yok", $"{string.Join(", ", kuralsizlar)} için tanımlı örnek SUT kuralı yok.", null));
        }
        var sirali = kartlar.OrderByDescending(k => k.Durum).ToList().AsReadOnly();
        return new KontrolPaneliIcerigi(sonuc.Durum, sirali.Count(k => k.Durum != KontrolDurumu.Uygun), sirali);
    }

    private static string CiftAnahtari(string a, string b) =>
        string.CompareOrdinal(a, b) < 0 ? $"{a}|{b}" : $"{b}|{a}";

    private static string KaynakMetni(bool ornek, string kod, string kaynak) =>
        ornek ? $"Örnek kural · {kod}" : $"{kod} · {kaynak}";
}
