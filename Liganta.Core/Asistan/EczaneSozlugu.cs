using System.Globalization;

namespace Liganta.Core.Asistan;

public sealed record SozlukMaddesi
{
    public SozlukMaddesi(string terim, string tanim, IReadOnlyList<string> anahtarlar, ProgramEkrani? hedef = null, IReadOnlyList<string>? haricler = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(terim);
        ArgumentException.ThrowIfNullOrWhiteSpace(tanim);
        ArgumentNullException.ThrowIfNull(anahtarlar);
        Terim = terim.Trim();
        Tanim = tanim.Trim();
        Anahtarlar = anahtarlar.Select(AsistanMetni.Duzle).Where(a => a.Length > 0).Distinct().ToList().AsReadOnly();
        if (Anahtarlar.Count == 0)
        {
            throw new ArgumentException("Sözlük maddesinin en az bir anahtarı olmalı.", nameof(anahtarlar));
        }
        Hedef = hedef;
        Haricler = (haricler ?? []).ToList().AsReadOnly();
    }

    public string Terim { get; }

    public string Tanim { get; }

    public IReadOnlyList<string> Anahtarlar { get; }

    public ProgramEkrani? Hedef { get; }

    public IReadOnlyList<string> Haricler { get; }

    public string KisaTanim
    {
        get
        {
            var nokta = Tanim.IndexOf(". ", StringComparison.Ordinal);
            return nokta < 0 ? Tanim : Tanim[..(nokta + 1)];
        }
    }

    public int Konum(string duzMetin, string kucukMetin)
    {
        if (Haricler.Any(h => kucukMetin.Contains(h, StringComparison.Ordinal)))
        {
            return -1;
        }
        var kelimeler = duzMetin.Split(' ');
        var enKucuk = -1;
        foreach (var anahtar in Anahtarlar)
        {
            var parcalar = anahtar.Split(' ');
            for (var i = 0; i + parcalar.Length <= kelimeler.Length; i++)
            {
                if ((enKucuk < 0 || i < enKucuk) && AnahtarUyarMi(kelimeler, parcalar, i))
                {
                    enKucuk = i;
                }
            }
        }
        return enKucuk;
    }

    public bool TamamiMi(string duzMetin)
    {
        ArgumentNullException.ThrowIfNull(duzMetin);
        var kelimeler = duzMetin.Split(' ');
        return Anahtarlar.Select(a => a.Split(' ')).Any(p => p.Length == kelimeler.Length && AnahtarUyarMi(kelimeler, p, 0));
    }

    private static bool AnahtarUyarMi(string[] kelimeler, string[] parcalar, int bas)
    {
        for (var j = 0; j < parcalar.Length; j++)
        {
            if (!KelimeUyarMi(kelimeler[bas + j], parcalar[j], j == parcalar.Length - 1))
            {
                return false;
            }
        }
        return true;
    }

    private static bool KelimeUyarMi(string kelime, string parca, bool son)
    {
        if (!kelime.StartsWith(parca, StringComparison.Ordinal))
        {
            return false;
        }
        if (!son)
        {
            return kelime.Length - parca.Length <= 3;
        }
        return parca.Length > 4 || kelime.Length - parca.Length <= 3;
    }
}

public static class EczaneSozlugu
{
    public const string SutTerimi = "SUT (Sağlık Uygulama Tebliği)";

    public const string BilinmeyenTerimMetni = "Bu terim programın sözlüğünde yok.";

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly string[] YerSorusuKokleri = ["nasil", "nerede", "nereden", "nereye", "hangi ekran"];

    private static readonly string[] TanimKokleri =
    [
        "nedir", "ne demek", "ne ise yarar", "ne ise yariyor", "ne icin", "ne yapar", "amaci", "amac", "acilimi",
        "acilim", "anlami", "anlama", "neye denir", "nelerdir", "hakkinda", "bilgi ver", "anlat", "acikla", "tanimi"
    ];

    public static IReadOnlyList<SozlukMaddesi> Maddeler { get; } =
    [
        new(SutTerimi,
            "SGK'nın hangi ilaç ve tedavinin hangi koşullarla (doz sınırı, rapor şartı, uzman hekim gibi) ödeneceğini belirleyen tebliğdir. Resmî Gazete'de yayımlanır ve sık sık değişir; eski tarihli reçete, kendi tarihindeki kurala göre denetlenir. Yayımlanan değişikliğe eczane uymak zorundadır; programda eczacı yalnızca programın hazırladığı kuralı onaylar ya da hatalı bulur. Programdaki SUT kuralları örnek kuraldır.",
            ["sut", "saglik uygulama tebligi"], ProgramEkrani.SutTakibi, ["süt"]),
        new("SGK (Sosyal Güvenlik Kurumu)",
            "Çalışanların, emeklilerin ve onların bakmakla yükümlü olduğu kişilerin sağlık giderlerini karşılayan kamu kurumudur. Eczane, SGK'lı hastanın reçete bedelinin kurum payını SGK'dan alır.",
            ["sgk", "sosyal guvenlik kurumu", "sosyal guvenlik"]),
        new("MEDULA",
            "SGK'nın eczane, hastane ve hekimlerle bağlantı kurduğu çevrim içi sistemdir. Eczane e-reçeteyi MEDULA'dan sorgular, karşılar ve provizyon alır. Bu programda MEDULA simülatörle çalışır.",
            ["medula"], ProgramEkrani.ReceteKarsila),
        new("İTS (İlaç Takip Sistemi)",
            "TİTCK'nın her ilaç kutusunu karekoduyla üretimden hastaya kadar izlediği sistemdir. Eczane aldığı ve sattığı kutuları İTS'ye bildirir; böylece sahte ya da çalıntı ilaç satılamaz.",
            ["its", "ilac takip sistemi", "ilac takip"]),
        new("TİTCK (Türkiye İlaç ve Tıbbi Cihaz Kurumu)",
            "Sağlık Bakanlığına bağlı, ilaçlara ruhsat veren, ilaç fiyatlarını ve ilaç listelerini yayımlayan, İTS'yi yöneten kurumdur.",
            ["titck", "ilac ve tibbi cihaz kurumu", "tibbi cihaz kurumu"]),
        new("e-Nabız",
            "Sağlık Bakanlığının kişisel sağlık kaydı sistemidir. Vatandaş tahlil, reçete, muayene ve rapor bilgilerini buradan görür.",
            ["e nabiz", "enabiz", "nabiz"]),
        new("Provizyon",
            "MEDULA'nın, reçetenin SGK tarafından karşılanacağına verdiği onaydır. Eczane provizyon almadan ilacı SGK hesabına veremez; provizyon reddedilirse ret nedeni bildirilir.",
            ["provizyon"], ProgramEkrani.ReceteKarsila),
        new("Katılım payı",
            "Hastanın ilaç bedeline kendi cebinden katıldığı tutardır. Reçete başına sabit bir tutar ile ilaç bedelinin bir yüzdesinden oluşur (çalışanlarda %20, emeklilerde %10); raporlu ilaçlar gibi bazı durumlarda yüzde kısmı alınmaz.",
            ["katilim payi", "katki payi", "katilim pay", "katki pay"], ProgramEkrani.ReceteKarsila),
        new("İlaç raporu",
            "Hekimin ya da sağlık kurulunun hastanın tanısını, ilacı, dozunu ve süresini yazdığı belgedir. SUT bazı ilaçların ödenmesi için rapor şartı koyar; raporlu ilaçta ilaç payı genellikle alınmaz.",
            ["ilac raporu", "saglik kurulu raporu", "rapor sarti", "rapor"]),
        new("Karekod",
            "İlaç kutusundaki iki boyutlu (DataMatrix) koddur. Ürün numarasını (GTIN), seri numarasını, parti numarasını ve son kullanma tarihini taşır; her kutunun karekodu tektir.",
            ["karekod", "kare kod", "datamatrix"]),
        new("Miad",
            "İlacın son kullanma tarihidir. Miadı geçmiş ilaç satılamaz; program miadı yaklaşan kutuları ayrıca listeler.",
            ["miad", "miat", "son kullanma tarihi", "skt"], ProgramEkrani.StokVeUrunler),
        new("Eşdeğer ilaç",
            "Aynı etken maddeyi aynı miktarda ve aynı biçimde (tablet, şurup gibi) içeren, başka firmanın ürettiği ilaçtır (jenerik ya da muadil). SGK eşdeğer ilaçlarda ödemeyi gruptaki ucuz ilaçlara göre sınırlar; aradaki farkı hasta öder.",
            ["esdeger", "jenerik", "muadil"]),
        new("Etken madde",
            "İlaca etkisini veren maddedir. Örneğin Parol'ün etken maddesi parasetamoldür; aynı etken maddeli ilaçlar birbirinin eşdeğeri olabilir.",
            ["etken madde", "etkin madde"]),
        new("ATC kodu",
            "Dünya Sağlık Örgütünün ilaçları etki ettikleri organa ve kimyasal yapılarına göre sınıflandırdığı koddur. Örneğin parasetamolün ATC kodu N02BE01'dir.",
            ["atc"]),
        new("Renkli reçeteler",
            "Kötüye kullanılabilecek ilaçlar için kullanılan özel reçetelerdir. Kırmızı reçete uyuşturucu (narkotik) ilaçlar, yeşil reçete psikotrop ilaçlar içindir; turuncu ve mor reçete de bazı özel ilaçlar için kullanılır. Normal reçete beyazdır.",
            ["renkli recete", "kirmizi recete", "yesil recete", "turuncu recete", "mor recete"]),
        new("Giden kutusu",
            "MEDULA'ya ulaşılamadığında gönderilemeyen reçetelerin beklediği sıradır. Girilen bilgi kaybolmaz; bağlantı dönünce program reçeteleri sırayla kendisi gönderir.",
            ["giden kutu"], ProgramEkrani.ReceteKarsila),
        new("Veresiye",
            "Hastanın parasını sonra ödemek üzere aldığı ilaç ya da ürün borcudur. Programda Hastalar ve veresiye ekranından tahsil edilir.",
            ["veresiye"], ProgramEkrani.HastalarVeVeresiye),
        new("İlk biten ilk çıkar",
            "Satışta miadı en yakın olan kutunun önce verilmesi kuralıdır (İngilizce kısaltması FEFO). Böylece kutular miadı geçmeden satılır; program stoktan düşerken bu kuralı kendisi uygular.",
            ["ilk biten ilk cikar", "fefo"], ProgramEkrani.StokVeUrunler)
    ];

    public static bool TanimSorusuMu(string duzMetin)
    {
        ArgumentNullException.ThrowIfNull(duzMetin);
        if (AsistanMetni.HerhangiKokVarMi(duzMetin, TanimKokleri))
        {
            return true;
        }
        var kelimeler = duzMetin.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return kelimeler.Length > 0 && kelimeler[^1] == "ne";
    }

    public static IReadOnlyList<SozlukMaddesi> Bul(string? soru)
    {
        var duz = AsistanMetni.Duzle(soru);
        if (duz.Length == 0)
        {
            return [];
        }
        var kucuk = (soru ?? string.Empty).ToLower(Turkce);
        return Maddeler
            .Select(m => (Madde: m, Konum: m.Konum(duz, kucuk)))
            .Where(x => x.Konum >= 0)
            .OrderBy(x => x.Konum)
            .Select(x => x.Madde)
            .ToList();
    }

    public static IReadOnlyList<SozlukMaddesi> Eslestir(string? soru)
    {
        var duz = AsistanMetni.Duzle(soru);
        if (duz.Length == 0 || AsistanMetni.HerhangiKokVarMi(duz, YerSorusuKokleri))
        {
            return [];
        }
        var bulunanlar = Bul(soru);
        if (bulunanlar.Count == 0)
        {
            return [];
        }
        if (TanimSorusuMu(duz) || YalnizcaTerimMi(duz, bulunanlar))
        {
            return bulunanlar.Take(3).ToList();
        }
        return [];
    }

    private static bool YalnizcaTerimMi(string duzMetin, IReadOnlyList<SozlukMaddesi> bulunanlar) =>
        bulunanlar.Count == 1 && bulunanlar[0].TamamiMi(duzMetin);

    public static AsistanYaniti Yanit(IReadOnlyList<SozlukMaddesi> maddeler)
    {
        ArgumentNullException.ThrowIfNull(maddeler);
        if (maddeler.Count == 0)
        {
            return new AsistanYaniti(BilinmeyenTerimMetni, YanitKaynagi.Sozluk);
        }
        if (maddeler.Count == 1)
        {
            var madde = maddeler[0];
            return new AsistanYaniti($"{madde.Terim}: {madde.Tanim}", YanitKaynagi.Sozluk, hedef: madde.Hedef);
        }
        return new AsistanYaniti(
            "Sorunuzda geçen terimler:",
            YanitKaynagi.Sozluk,
            maddeler.Select(m => $"{m.Terim}: {m.Tanim}").ToList(),
            hedef: maddeler.Select(m => m.Hedef).FirstOrDefault(h => h is not null));
    }
}
