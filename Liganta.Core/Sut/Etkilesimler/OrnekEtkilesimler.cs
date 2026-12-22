namespace Liganta.Core.Sut.Etkilesimler;

public static class OrnekEtkilesimler
{
    public const string Kaynak = "Örnek kural: sık görülen etkileşimlerden sadeleştirilmiş demo listesi; gerçek kullanımda güncel etkileşim veritabanıyla doğrulanır";

    public static IReadOnlyList<EtkilesimKurali> IlacIlac { get; } =
    [
        new("VARFARIN-NSAII", ["B01AA"], ["M01A"], KontrolDurumu.Risk, "Varfarin ile ağrı kesici (NSAİİ) birlikte kanama riskini artırır."),
        new("NSAII-NSAII", ["M01A"], ["M01A"], KontrolDurumu.Risk, "İki ağrı kesici (NSAİİ) birlikte mide kanaması ve böbrek hasarı riskini artırır; tek NSAİİ yeterlidir."),
        new("VARFARIN-ASA", ["B01AA"], ["B01AC06", "N02BA01"], KontrolDurumu.Risk, "Varfarin ile aspirin birlikte kanama riskini artırır."),
        new("KLOPIDOGREL-PPI", ["B01AC04"], ["A02BC01", "A02BC05"], KontrolDurumu.Uyari, "Omeprazol ve esomeprazol klopidogrelin etkisini azaltabilir; pantoprazol tercih edilebilir."),
        new("STATIN-MAKROLID", ["C10AA01", "C10AA05"], ["J01FA09", "J01FA01"], KontrolDurumu.Risk, "Simvastatin ve atorvastatin klaritromisin ya da eritromisinle kas hasarı (miyopati) riskini artırır."),
        new("ACEI-SPIRONOLAKTON", ["C09A", "C09B", "C09C", "C09D"], ["C03DA"], KontrolDurumu.Uyari, "Tansiyon ilacı (ACE/ARB) ile spironolakton kanda potasyumu yükseltebilir."),
        new("LEVOTIROKSIN-KALSIYUM-DEMIR", ["H03AA"], ["A12AA", "B03A"], KontrolDurumu.Uyari, "Kalsiyum ve demir levotiroksinin emilimini azaltır; en az 4 saat arayla alınmalı."),
        new("SSRI-TRAMADOL", ["N06AB"], ["N02AX02"], KontrolDurumu.Risk, "Antidepresan (SSRİ) ile tramadol serotonin sendromu riskini artırır."),
        new("BENZODIAZEPIN-OPIOID", ["N05BA", "N05CD"], ["N02A"], KontrolDurumu.Risk, "Benzodiazepin ile opioid birlikte solunum baskılanması riskini artırır."),
        new("SILDENAFIL-NITRAT", ["G04BE"], ["C01DA"], KontrolDurumu.Risk, "Sildenafil ile nitratlı ilaç birlikte ciddi tansiyon düşmesi yapar.")
    ];

    public static IReadOnlyList<BesinEtkilesimi> IlacBesin { get; } =
    [
        new("STATIN-GREYFURT", ["C10AA01", "C10AA05"], "Greyfurt suyu", KontrolDurumu.Uyari, "Greyfurt suyu ilacın kandaki düzeyini artırır; tedavi süresince içilmemeli."),
        new("VARFARIN-K-VITAMINI", ["B01AA"], "Yeşil yapraklı sebzeler", KontrolDurumu.Uyari, "K vitamini varfarinin etkisini değiştirir; ıspanak, brokoli gibi sebzeler her gün benzer miktarda yenmeli."),
        new("LEVOTIROKSIN-KAHVE-SUT", ["H03AA"], "Kahve ve süt ürünleri", KontrolDurumu.Uyari, "Sabah aç karnına alınmalı; kahve ve süt ürünleri için en az 30-60 dakika beklenmeli."),
        new("KINOLON-TETRASIKLIN-SUT", ["J01MA", "J01AA"], "Süt ürünleri", KontrolDurumu.Uyari, "Süt, yoğurt ve kalsiyum ilacın emilimini azaltır; 2 saat arayla alınmalı."),
        new("METRONIDAZOL-ALKOL", ["J01XD01", "P01AB01"], "Alkol", KontrolDurumu.Risk, "Alkolle birlikte şiddetli bulantı, kusma ve çarpıntı yapar; tedavi bitiminden 3 gün sonrasına kadar alkol alınmamalı."),
        new("BENZODIAZEPIN-ALKOL", ["N05BA", "N05CD"], "Alkol", KontrolDurumu.Risk, "Alkol uyku hali ve solunum baskılanmasını artırır; birlikte alınmamalı.")
    ];
}
