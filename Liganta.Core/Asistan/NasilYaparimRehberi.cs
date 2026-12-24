namespace Liganta.Core.Asistan;

public sealed record RehberEslesmesi(RehberKonusu Konu, int Puan, bool Kesin);

public static class NasilYaparimRehberi
{
    public const int KesinPuan = 2;

    public const int SorusuzKesinPuan = 4;

    public static IReadOnlyList<RehberKonusu> Konular { get; } =
    [
        new("recete-karsila", "E-reçete karşılama",
            "E-reçeteyi numarasıyla açıp kutuları okutarak karşılarsınız.",
            ProgramEkrani.ReceteKarsila,
            ["recete karsila", "e recete", "erecete", "recete gir", "recete ac", "recete yap", "karsila", "recete"],
            [
                "Soldaki menüden Reçete karşıla'yı açın (F4).",
                "E-reçete numarasını üstteki kutuya yazıp Enter'a basın.",
                "Her ilacın kutusundaki karekodu aynı kutuya okutun.",
                "Sağdaki kontrol panelinde SUT ve etkileşim uyarılarını okuyun.",
                "F9 ile MEDULA'ya gönderin, sonra katılım payını Nakit al ya da Kartla al ile alın."
            ]),
        new("giden-kutusu", "MEDULA yanıt vermezse (giden kutusu)",
            "MEDULA'ya ulaşılamayan reçeteler giden kutusunda bekler; bağlantı dönünce kendiliğinden gönderilir.",
            ProgramEkrani.ReceteKarsila,
            ["giden kutu", "giden", "medula yanit", "medula cok", "medula kapali", "medula gitmi", "gonderilmey", "gonderilemedi"],
            [
                "Reçete karşıla ekranını açın.",
                "Giden kutusunda bekleyen varsa üstte sarı şerit görünür; hemen denemek için şeritteki Şimdi gönder'e basın.",
                "Bekleyenlerin listesi için sağ üstteki Listeler > Giden kutusu'nu seçin.",
                "İlaçları beklemeden verebilirsiniz; MEDULA dönünce reçeteler sırayla gönderilir."
            ]),
        new("yarim-recete", "Yarım kalan reçeteye dönme",
            "Bir reçeteyi bekletip başka reçeteye geçebilir, sonra kaldığınız yerden devam edebilirsiniz.",
            ProgramEkrani.ReceteKarsila,
            ["yarim kal", "yarim", "beklet", "kaldigim", "kaldigi yer"],
            [
                "Reçete karşıla ekranını açın.",
                "Açık reçeteyi bekletmek için F8 Yeni reçete'ye basın.",
                "Geri dönmek için sağ üstteki Listeler > Yarım kalanlar'dan reçeteyi seçin."
            ]),
        new("reddedilen-recete", "Reddedilen reçeteler",
            "MEDULA'nın reddettiği reçeteleri ret nedeniyle birlikte görebilirsiniz.",
            ProgramEkrani.ReceteKarsila,
            ["reddedil", "red", "ret neden", "reddet"],
            [
                "Reçete karşıla ekranını açın.",
                "Sağ üstteki Listeler > Reddedilenler'i seçin.",
                "Listede her reçetenin ret nedeni yazar; reçeteyi seçip açabilirsiniz."
            ]),
        new("elle-recete", "Elle reçete girme",
            "Numarası okunamayan ya da kâğıt reçeteyi elle girebilirsiniz.",
            ProgramEkrani.ReceteKarsila,
            ["elle", "manuel", "kagit recete", "elden"],
            [
                "Reçete karşıla ekranında Elle reçete gir'e basın.",
                "Hasta, hekim ve reçete bilgilerini yazın; yeni ilaç için en alttaki boş satıra yazın.",
                "Reçeteyi kaydet'e basın, sonra kutuları okutun."
            ]),
        new("sut-uyarisi", "SUT ve etkileşim uyarıları",
            "Reçete açılınca kural motoru SUT ve etkileşim kontrolünü yapar; uyarılar sağdaki kontrol panelinde görünür.",
            ProgramEkrani.ReceteKarsila,
            ["sut", "uyari", "etkilesim", "kontrol panel", "sade acikla", "kural"],
            [
                "Reçete açılınca sağdaki kontrol paneli uyarıları gösterir.",
                "Simge, Kısa ve Tam düğmeleriyle paneli küçültüp büyütün.",
                "Tam görünümde bir uyarının altındaki Sade açıkla'ya basınca asistan uyarıyı sade dille anlatır.",
                "Kararı kural motoru verir; kurallar örnek kuraldır, son karar eczacınındır."
            ]),
        new("perakende-satis", "Perakende satış",
            "Reçetesiz ürünleri Perakende satış ekranından satarsınız.",
            ProgramEkrani.PerakendeSatis,
            ["perakende", "satis yap", "satis nasil", "urun sat", "sepet", "fis kes", "barkod okut"],
            [
                "Soldaki menüden Perakende satış'ı açın (F5).",
                "Ürünün barkodunu ya da karekodunu okutun veya adını yazın (F2).",
                "Sağdaki Nakit ya da Kart (POS) düğmesini seçin; nakitte alınan tutarı yazınca para üstü hesaplanır.",
                "Ödemeyi al'a basın (F9); satış tamamlanır ve stoktan düşer."
            ]),
        new("satis-beklet", "Satışı bekletme ya da iptal",
            "Yarım kalan satışı bekletebilir ya da iptal edebilirsiniz.",
            ProgramEkrani.PerakendeSatis,
            ["satisi beklet", "satis iptal", "satisi iptal", "iptal et", "yarim satis"],
            [
                "Perakende satış ekranını açın.",
                "Bekletmek için Satışı beklet'e (F8), vazgeçmek için Satışı iptal et'e (F12) basın.",
                "Bekleyen satışlar Sepeti aç ile geri açılır."
            ]),
        new("kasa-ac", "Kasayı açma",
            "Güne başlarken kasayı açılış nakdiyle açarsınız.",
            ProgramEkrani.Kasa,
            ["kasa ac", "kasayi ac", "acilis nakd", "gune basla", "kasa", "acar", "acma", "acabilir", "acilir"],
            [
                "Soldaki menüden Kasa'yı açın.",
                "Açılış nakdi kutusuna kasadaki parayı yazın.",
                "Kasayı aç'a basın."
            ]),
        new("gun-sonu", "Gün sonu ve kasayı kapatma",
            "Gün sonunda nakdi sayıp günü kapatırsınız; gün sonunu eczacı ya da muhasebeci yapar.",
            ProgramEkrani.Kasa,
            ["gun sonu", "gunu kapat", "kasa kapat", "kasayi kapat", "kasa say", "kasa", "kapat"],
            [
                "Kasa ekranını açın.",
                "Günü kapat ve gün sonu raporunu al'a basın.",
                "Saydığınız nakdi yazın; fark varsa program gösterir.",
                "Günü kapat'a basarak günü bitirin."
            ]),
        new("masraf", "Masraf, para yatırma ve çekme",
            "Kasadan çıkan ya da kasaya giren parayı Kasa ekranından işlersiniz.",
            ProgramEkrani.Kasa,
            ["masraf", "gider", "para yatir", "para cek", "kasaya para", "kasadan para"],
            [
                "Kasa ekranını açın.",
                "Masraf ekle, Para yatır ya da Para çek düğmesine basın.",
                "Tutarı ve açıklamayı yazıp kaydedin."
            ]),
        new("veresiye-tahsil", "Veresiye kapatma (tahsilat)",
            "Hastanın veresiye borcunu Hastalar ve veresiye ekranından tahsil edersiniz.",
            ProgramEkrani.HastalarVeVeresiye,
            ["veresiye", "borc", "tahsil", "kapat"],
            [
                "Soldaki menüden Hastalar ve veresiye'yi açın.",
                "Listeden hastayı seçin; Veresiyesi var süzgeci yalnızca borçluları gösterir.",
                "Tahsil et'e basın, tahsil edilen tutarı ve ödeme şeklini girip kaydedin."
            ]),
        new("veresiye-ac", "Veresiye hesabı açma",
            "Hastaya veresiye hesabını Hastalar ve veresiye ekranından açarsınız.",
            ProgramEkrani.HastalarVeVeresiye,
            ["veresiye hesab", "hesap ac", "veresiye ac", "veresiye defter"],
            [
                "Hastalar ve veresiye ekranını açın.",
                "Listeden hastayı seçin.",
                "Veresiye hesabı aç'a basın."
            ]),
        new("hasta-ekle", "Hasta ekleme",
            "Yeni hastayı Hastalar ve veresiye ekranından kaydedersiniz.",
            ProgramEkrani.HastalarVeVeresiye,
            ["hasta ekle", "yeni hasta", "hasta kayd", "hasta kaydet", "musteri ekle", "hasta", "ekle"],
            [
                "Soldaki menüden Hastalar ve veresiye'yi açın.",
                "Hasta ekle'ye basın.",
                "Ad soyadı yazın; T.C. kimlik no, telefon ve doğum tarihi isteğe bağlıdır.",
                "Kaydet'e basın."
            ]),
        new("sms-hatirlatma", "İlaç bitiyor SMS'i",
            "Düzenli ilaç kullanan hastaya ilacı bitmeden SMS ile hatırlatma gönderebilirsiniz.",
            ProgramEkrani.HastalarVeVeresiye,
            ["sms", "hatirlat", "mesaj gonder", "ilaci bit"],
            [
                "Hastalar ve veresiye ekranında hastayı seçin.",
                "İzinler ve hatırlatma kartında SMS iznini aç'a basın.",
                "Düzenli kullandığı ilaçlar listesine ilacı ekleyin.",
                "İlacı bitmek üzereyse İlacınız bitiyor SMS'i gönder'e basın."
            ]),
        new("stok-ara", "Stokta ürün arama",
            "Bir ürünün stoğunu ve raftaki kutularını Stok ve ürünler ekranında görürsünüz.",
            ProgramEkrani.StokVeUrunler,
            ["stok bak", "stoga bak", "stokta ara", "urun ara", "ilac ara", "urun bul", "ilac bul", "stok ekran"],
            [
                "Soldaki menüden Stok ve ürünler'i açın.",
                "Ürün adı ya da barkod ara kutusuna yazın (F2).",
                "Listeden ürünü seçince raftaki kutular ve miadları altta görünür."
            ]),
        new("miad", "Miadı yaklaşan ürünler",
            "Son kullanma tarihi yaklaşan kutuları Stok ve ürünler ekranında süzersiniz.",
            ProgramEkrani.StokVeUrunler,
            ["miad", "son kullanma", "skt", "tarihi gec", "bozul", "miadi yaklas"],
            [
                "Stok ve ürünler ekranını açın.",
                "Miadı 60 gün içinde süzgecine basın.",
                "Ana sayfadaki Şimdi ilgilenmeniz gerekenler kartından Listeyi aç ile de ulaşabilirsiniz."
            ]),
        new("kritik-stok", "Kritik stok ve tükenenler",
            "Kritik seviyenin altına düşen ürünleri Stok ve ürünler ekranında süzersiniz.",
            ProgramEkrani.StokVeUrunler,
            ["kritik", "azal", "tuken", "eksik urun", "siparis ver", "siparis listesi"],
            [
                "Stok ve ürünler ekranını açın.",
                "Kritik seviyede süzgecine basın; kritik seviyenin altındaki ürünler listelenir.",
                "Tükenenler süzgeci stoğu sıfır olan ürünleri gösterir."
            ]),
        new("sayim", "Stok sayımı",
            "Raftaki kutuları sayıp sistemdeki stokla karşılaştırırsınız.",
            ProgramEkrani.StokVeUrunler,
            ["sayim", "stok say", "sayma", "envanter"],
            [
                "Stok ve ürünler ekranında Sayım başlat'a basın.",
                "Sayılacak ürünleri seçip Sayımı başlat'a basın.",
                "Saydığınız adetleri yazın; eksik, fazla ve tutar farkı altta görünür.",
                "Sayımı uygula ile stok düzeltilir."
            ]),
        new("stok-dosyasi", "Dosyadan stok yükleme",
            "Eczacı, ürünleri ve kutuları Excel ya da CSV dosyasından toplu ekler.",
            ProgramEkrani.StokVeUrunler,
            ["dosyadan yukle", "stok yukle", "stok dosya", "excelden", "excel dosya", "csv", "sablon", "toplu ekle", "toplu urun"],
            [
                "Stok ve ürünler ekranında Dosyadan yükle'ye basın.",
                "Boş şablon indir ile şablonu alıp Excel'de doldurun.",
                "Dosya seç ile dosyayı seçin; hatalı satırlar nedeniyle listelenir.",
                "Hata yoksa Stoğa yükle'ye basın. Aynı dosya ikinci kez yüklenirse stok artmaz."
            ]),
        new("urun-ekle", "Yeni ürün ekleme",
            "Stokta olmayan bir ürünü Stok ve ürünler ekranından eklersiniz.",
            ProgramEkrani.StokVeUrunler,
            ["urun ekle", "yeni urun", "ilac ekle", "urun kart", "yeni ilac", "urun", "ekle"],
            [
                "Stok ve ürünler ekranında Ürün ekle'ye basın.",
                "Ürün türünü seçip adı, barkodu, fiyatı ve KDV oranını yazın.",
                "Kaydet'e basın."
            ]),
        new("fiyat", "Fiyat listesi onayı",
            "Depodan gelen yeni fiyatları karşılaştırıp onayladıklarınızı uygularsınız.",
            ProgramEkrani.StokVeUrunler,
            ["fiyat", "zam", "fiyat liste", "fiyat degis"],
            [
                "Stok ve ürünler ekranında Fiyatları gözden geçir'e basın.",
                "Fiyat listesini yapıştırın ya da Dosya seç ile açıp Karşılaştır'a basın.",
                "Değişenleri inceleyip Seçilenleri onayla'ya basın; onaylamadığınız fiyat değişmez."
            ]),
        new("mal-kabul", "Mal kabul",
            "Depodan gelen kutuları karekodlarıyla okutup stoğa işlersiniz.",
            ProgramEkrani.SiparisVeAlim,
            ["mal kabul", "depodan gel", "gelen kutu", "gelen mal", "alim", "stoga gir", "stok gir"],
            [
                "Soldaki menüden Sipariş ve alım'ı açın (F7).",
                "Mal kabul sekmesinde gelen kutuların karekodunu okutun.",
                "Bitince Mal kabulü bitir'e basın; kutular stoğa girer."
            ]),
        new("kullanici-ekle", "Kullanıcı ekleme ve yetkiler",
            "Yeni çalışanı Ayarlar > Kullanıcılar ve yetkiler bölümünden eklersiniz; bunu yalnızca eczacı yapar.",
            ProgramEkrani.Ayarlar,
            ["kullanici", "personel", "calisan", "kalfa ekle", "yetki", "rol", "ekle"],
            [
                "Ayarlar > Kullanıcılar ve yetkiler'i açın.",
                "Kullanıcı ekle'ye basın; ad soyad, kullanıcı adı, rol ve ilk parolayı yazın.",
                "Kullanıcıyı ekle ile kaydedin; rolün yetkileri altta görünür.",
                "Ayrılan çalışanı silmek yerine Pasifleştir ile kapatın."
            ]),
        new("parola", "Parola değiştirme",
            "Kendi parolanızı sol alttaki adınızdan değiştirirsiniz.",
            ProgramEkrani.AnaSayfa,
            ["parola", "sifre", "degistir", "unuttum"],
            [
                "Sol alttaki adınıza tıklayın.",
                "Açılan pencerede yeni parolayı iki kez yazın.",
                "Parolayı kaydet'e basın."
            ]),
        new("tema", "Karanlık ve aydınlık tema",
            "Programın görünümünü üst çubuktan ya da Ayarlar > Görünüm'den değiştirirsiniz.",
            ProgramEkrani.Ayarlar,
            ["tema", "karanlik", "aydinlik", "gece mod", "gorunum", "renk"],
            [
                "Üst çubuktaki ay ya da güneş simgesine basın.",
                "Ayarlar > Görünüm'den Aydınlık, Karanlık ya da Windows'a uy seçebilirsiniz."
            ]),
        new("disa-aktar", "Verileri dışa aktarma",
            "Eczanenin verilerini Excel dosyası olarak kaydedebilirsiniz.",
            ProgramEkrani.Ayarlar,
            ["disa aktar", "yedek", "excel", "veri indir", "verilerim"],
            [
                "Ayarlar > Verilerim'i açın.",
                "Tüm veriyi dışa aktar'a basıp kaydedeceğiniz yeri seçin.",
                "Listelerdeki Excel'e aktar düğmesi yalnızca o listeyi kaydeder."
            ]),
        new("demo", "Demo paneli",
            "Sunumda MEDULA, İTS ve POS'un davranışını ve sıradaki reçeteyi Demo panelinden seçersiniz.",
            ProgramEkrani.Ayarlar,
            ["demo", "simulator", "senaryo"],
            [
                "Ayarlar > Demo paneli'ni açın.",
                "MEDULA, İTS ve POS için onay, ret, çöküş ya da kilitlenme durumunu seçin.",
                "Sıradaki reçete ile bir sonraki e-reçetenin senaryosunu seçin.",
                "Hazır demo verisine geç bütün kayıtları silip demo eczanesini baştan kurar."
            ]),
        new("rapor", "Raporlar ve işlem kaydı",
            "Hazır raporları ve kimin hangi işlemi yaptığını Raporlar ekranında görürsünüz.",
            ProgramEkrani.Raporlar,
            ["rapor", "gunluk satis", "en cok satan", "ciro", "islem kayd", "denetim", "kim yapti", "kim sildi"],
            [
                "Soldaki menüden Raporlar'ı açın.",
                "Üstten bir rapor seçin: günlük satış özeti, en çok satanlar, açık veresiyeler ya da kullanıcı işlem kaydı.",
                "Dönemi seçin; Excel'e aktar ya da PDF'e aktar ile raporu kaydedebilirsiniz."
            ]),
        new("its-karsilastirma", "Stok ile İTS'yi karşılaştırma",
            "Program, karekodlu kutuları İTS kayıtlarıyla karşılaştırır ve tutmayan kutuları olası nedeniyle listeler.",
            ProgramEkrani.ItsVeKarekod,
            ["its karsilastir", "its ile", "its tutmuyor", "its fark", "its bildirim", "satis tusu"],
            [
                "Soldaki menüden Ürünler > İTS ve karekod'u açın; karşılaştırma kendiliğinden yapılır.",
                "Tutmayan her kutunun yanında olası neden yazar, önce kutunun rafta olup olmadığına bakın.",
                "Satış tuşuna basılmamışsa Stoktan düş, mal kabulde okutulmamışsa Stoğa al, bildirimi gitmemişse İTS'ye bildir yazısına basın.",
                "İTS yanıt vermezse bildirimler sırada bekler, bağlantı dönünce kendiliğinden gider."
            ]),
        new("sut-degisikligi", "SUT değişikliğini kurala geçirme",
            "Yayımlanan SUT değişikliği yürürlüktedir; SUT takibinde programın hazırladığı kuralı onaylar ya da kural hatalıysa bildirirsiniz.",
            ProgramEkrani.HastalarVeVeresiye,
            ["sut degisikligi", "sut duyurusu", "sut takib", "kurali onayla", "kural hatali", "yeniden incele", "resmi gazete"],
            [
                "Soldaki menüden Hastalar ve kurum > SUT takibi'ni açın.",
                "Kartta Asıl metni aç ile duyurunun tamamını okuyun ve kesik çizgili kutudaki kuralla karşılaştırın.",
                "Kural doğruysa Kuralı onayla'ya basın; kural yürürlük tarihinden itibaren reçete kontrolüne girer.",
                "Kural yanlışsa Kural hatalı'ya basıp neyin yanlış olduğunu yazın. SUT değişikliği yine yürürlüktedir; kural düzeltilene kadar bu ilaçlarda asıl metne göre elle kontrol yapın.",
                "Son değişikliklerde Yeniden incele'ye basınca kural yeniden onay bekleyenlere döner."
            ])
    ];

    public static RehberKonusu? Bul(string? kimlik) =>
        string.IsNullOrWhiteSpace(kimlik)
            ? null
            : Konular.FirstOrDefault(k => string.Equals(k.Kimlik, kimlik.Trim(), StringComparison.OrdinalIgnoreCase));

    public static RehberEslesmesi? Eslestir(string? soru)
    {
        var duz = AsistanMetni.Duzle(soru);
        if (duz.Length == 0)
        {
            return null;
        }
        var enIyi = Konular
            .Select(k => (Konu: k, Puan: k.Puanla(duz)))
            .Where(x => x.Puan > 0)
            .OrderByDescending(x => x.Puan)
            .ToList();
        if (enIyi.Count == 0)
        {
            return null;
        }
        var (konu, puan) = enIyi[0];
        var esit = enIyi.Count > 1 && enIyi[1].Puan == puan;
        var nasil = AsistanMetni.NasilSorusuMu(duz);
        var kesin = !esit && ((nasil && puan >= KesinPuan) || puan >= SorusuzKesinPuan);
        return new RehberEslesmesi(konu, puan, kesin);
    }
}
