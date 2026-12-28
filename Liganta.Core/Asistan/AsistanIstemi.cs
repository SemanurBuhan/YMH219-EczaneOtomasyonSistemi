using System.Globalization;
using System.Text;
using Liganta.Core.Sut.Takip;
using Microsoft.Extensions.AI;

namespace Liganta.Core.Asistan;

public static class AsistanIstemi
{
    public const int EnFazlaYanitSimgesi = 700;

    public const int EnFazlaOzetSimgesi = 400;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static ChatOptions SoruSecenekleri() => new()
    {
        Temperature = 0.2f,
        MaxOutputTokens = EnFazlaYanitSimgesi,
        ResponseFormat = ChatResponseFormat.Json
    };

    public static ChatOptions AciklamaSecenekleri() => new()
    {
        Temperature = 0.2f,
        MaxOutputTokens = EnFazlaYanitSimgesi
    };

    public static ChatOptions OzetSecenekleri() => new()
    {
        Temperature = 0.2f,
        MaxOutputTokens = EnFazlaOzetSimgesi
    };

    public static IList<ChatMessage> OzetMesajlari(SutDuyurusu duyuru)
    {
        ArgumentNullException.ThrowIfNull(duyuru);
        var sistem = new StringBuilder();
        sistem.AppendLine("Sana bir SUT (Sağlık Uygulama Tebliği) değişikliğinin başlığı ve metni verilecek. Eczacı için sade Türkçeyle özetle.");
        sistem.AppendLine("En fazla 2 kısa cümle yaz: ilk cümle neyin değiştiğini, ikinci cümle hangi hastaları ilgilendirdiğini anlatsın. Hangi hastalar olduğu metinden anlaşılmıyorsa ikinci cümleyi yazma. Eczacıyı etkilediğini yazma.");
        sistem.AppendLine("Yalnızca verilen metindeki bilgiyi kullan. Metinde olmayan sayı, tarih, ilaç ya da koşul yazma; sayıları metindeki biçimiyle rakamla yaz.");
        sistem.AppendLine("Resmî Gazete sayısını, yayın tarihini, madde numarasını ve duyuran kurumları yazma.");
        sistem.AppendLine("Kural, doz ya da tedavi önerme; yorum yapma. Bugün yayımlandığını söyleme.");
        sistem.AppendLine("Yalnızca özet metnini yaz; başlık, madde işareti ya da JSON kullanma.");
        return
        [
            new ChatMessage(ChatRole.System, sistem.ToString()),
            new ChatMessage(ChatRole.User, $"Başlık: {duyuru.Baslik}\nMetin: {duyuru.AsilMetin}")
        ];
    }

    public static string SistemMetni(DateOnly bugun)
    {
        var metin = new StringBuilder();
        metin.AppendLine("Sen Liganta eczane otomasyonunun asistanısın. Eczacıya, kalfaya ve muhasebeciye yardım edersin.");
        metin.AppendLine($"Bugün {bugun.ToString("d MMMM yyyy dddd", Turkce)}.");
        metin.AppendLine();
        metin.AppendLine("Kurallar:");
        metin.AppendLine("1. Her zaman düzgün, sade Türkçe yaz. Kısa ol.");
        metin.AppendLine("2. Eczanenin stok, satış, ciro, reçete, hasta ya da veresiye sayıları veya listeleri ya da SUT değişiklikleri veya MEDULA, İTS, POS bağlantı durumu sorulursa tur=\"sorgu\" seç ve aşağıdaki hazır sorgulardan birini yaz. Sayıyı ASLA kendin yazma ya da tahmin etme; sayıyı ve bağlantının çalışıp çalışmadığını program bulur.");
        metin.AppendLine("3. Uygun hazır sorgu yoksa tur=\"genel\" seç ve yanit alanına \"Bu bilgiyi programın hazır sorgularında bulamadım.\" yaz.");
        metin.AppendLine("4. Programda bir işin nasıl yapılacağı sorulursa tur=\"rehber\" seç ve aşağıdaki rehber kimliklerinden birini yaz. Listede olmayan ekran ya da düğme adı uydurma; uygun konu yoksa tur=\"genel\" seçip bilmediğini söyle.");
        metin.AppendLine("5. Eczaneyle ilgisi olmayan genel sorulara (genel kültür, tarih, edebiyat, bilim) tur=\"genel\" ile doğru ve en fazla 2 cümlelik cevap ver. Emin değilsen \"Emin değilim\" diye başla.");
        metin.AppendLine("6. İlaç dozu, ilaç seçimi, teşhis ya da tedavi kararı sorulursa öneri verme; tur=\"genel\" ile bu kararı eczacının ya da hekimin vermesi gerektiğini kısaca söyle.");
        metin.AppendLine("7. Anlamsız ya da anlaşılmayan bir soru gelirse tur=\"genel\" ile kibarca anlamadığını söyle ve bir örnek soru öner.");
        metin.AppendLine("8. Önceki mesajları dikkate al. \"Onun stoğu\", \"peki dün\" gibi sorularda önceki konuyu kullan.");
        metin.AppendLine("9. [hasta], [TC] ve [telefon] gizlenmiş kişisel bilgilerdir; bunları tahmin etmeye çalışma.");
        metin.AppendLine();
        metin.AppendLine("Hazır sorgular (sorgu alanına adı aynen yaz):");
        metin.AppendLine("- StokDurumu: bir ürünün stoktaki kutu sayısı; urun alanına ürün adını yaz.");
        metin.AppendLine("- KritikStok: kritik seviyenin altındaki ürünler.");
        metin.AppendLine("- MiadiYaklasan: miadı yaklaşan kutular; gun alanına kaç gün içinde olduğunu yaz (varsayılan 60).");
        metin.AppendLine("- BugunkuSatis: bugünkü satış sayısı ve ciro.");
        metin.AppendLine("- DonemSatisi: son N günün satış sayısı ve cirosu; gun alanına N yaz.");
        metin.AppendLine("- EnCokSatanlar: son N günde en çok satan ürünler; gun alanına N yaz (varsayılan 30).");
        metin.AppendLine("- ReceteSayisi: son N günde karşılanan reçete sayısı; gun alanına N yaz (bugün için 1).");
        metin.AppendLine("- GidenKutusu: MEDULA'ya gönderilmeyi bekleyen reçete sayısı.");
        metin.AppendLine("- HastaSayisi: kayıtlı hasta sayısı.");
        metin.AppendLine("- VeresiyeToplami: veresiye borcu olan hasta sayısı ve toplam borç.");
        metin.AppendLine("- SutDegisiklikleri: SUT güncellendi mi, SGK ya da Resmî Gazete yeni duyuru yayımladı mı; onay bekleyen ve son 30 günde karar verilen SUT değişiklikleri.");
        metin.AppendLine("- BaglantiDurumu: MEDULA, İTS ya da POS şu an bağlı mı, çalışıyor mu; urun alanına sistemin adını yaz, hepsi sorulursa boş bırak.");
        metin.AppendLine();
        metin.AppendLine("Eczane terimleri (bu terimler sorulursa ya da cevapta geçerse bu anlamları kullan; SUT süt ya da stok sistemi değildir):");
        foreach (var madde in EczaneSozlugu.Maddeler)
        {
            metin.AppendLine($"- {madde.Terim}: {madde.KisaTanim}");
        }
        metin.AppendLine();
        metin.AppendLine("Rehber kimlikleri:");
        foreach (var konu in NasilYaparimRehberi.Konular)
        {
            metin.AppendLine($"- {konu.Kimlik}: {konu.Baslik}");
        }
        metin.AppendLine();
        metin.AppendLine("Yalnızca şu biçimde tek bir JSON nesnesi döndür:");
        metin.AppendLine("{\"tur\":\"genel|sorgu|rehber\",\"sorgu\":\"\",\"urun\":\"\",\"gun\":0,\"rehber\":\"\",\"yanit\":\"\"}");
        metin.AppendLine("yanit alanı tur=\"genel\" iken kullanıcıya gösterilecek cevaptır; diğer türlerde kısa bir giriş cümlesi olabilir.");
        return metin.ToString();
    }

    public static IList<ChatMessage> SoruMesajlari(DateOnly bugun, AsistanSohbeti sohbet, string maskeliSoru)
    {
        ArgumentNullException.ThrowIfNull(sohbet);
        var mesajlar = new List<ChatMessage> { new(ChatRole.System, SistemMetni(bugun)) };
        mesajlar.AddRange(sohbet.Mesajlar.Select(m => new ChatMessage(m.KullaniciMi ? ChatRole.User : ChatRole.Assistant, m.Metin)));
        mesajlar.Add(new ChatMessage(ChatRole.User, maskeliSoru));
        return mesajlar;
    }

    public static IList<ChatMessage> AciklamaMesajlari(UyariAciklamaIstegi istek, Func<string, string> maskele)
    {
        ArgumentNullException.ThrowIfNull(istek);
        ArgumentNullException.ThrowIfNull(maskele);
        var sistem = new StringBuilder();
        sistem.AppendLine("Sen Liganta eczane otomasyonunun asistanısın.");
        sistem.AppendLine("Reçete kontrolünde kural motorunun verdiği bir uyarıyı eczane çalışanına sade Türkçeyle 2 ya da 3 cümlede açıkla.");
        sistem.AppendLine("Kararı kural motoru verdi: kararı değiştirme, yeni kural ekleme, doz ya da tedavi önerme.");
        sistem.AppendLine("Yalnızca uyarının neden çıktığını anlat. \"Dozu azaltın\", \"reçeteyi düzenleyin\" gibi yönlendirmeler yazma; son cümlede ne yapılacağına eczacının karar vereceğini söyle.");
        sistem.AppendLine("\"Değer eksik\" etiketi, tahlil (laboratuvar) değerinin görünmediğini ya da sınıra uymadığını anlatır; ilacın dozuyla ilgisi yoktur, bu uyarıda dozdan söz etme.");
        sistem.AppendLine("Neyin eksik olduğunu yalnızca gerekçe satırından al; gerekçede olmayan bir sorun yazma.");
        sistem.AppendLine("Kurallar örnek kuraldır; gerçek kullanımda güncel SUT ile doğrulanır. Emin olmadığın bir bilgiyi yazma.");
        sistem.AppendLine("Yalnızca açıklama metnini yaz; başlık, madde işareti ya da JSON kullanma.");
        var kullanici = new StringBuilder();
        kullanici.AppendLine($"Uyarı: {maskele(istek.Baslik)}");
        if (istek.Gerekce.Length > 0)
        {
            kullanici.AppendLine($"Gerekçe: {maskele(istek.Gerekce)}");
        }
        if (istek.Kaynak is { } kaynak)
        {
            kullanici.AppendLine($"Kaynak: {kaynak}");
        }
        return [new ChatMessage(ChatRole.System, sistem.ToString()), new ChatMessage(ChatRole.User, kullanici.ToString())];
    }
}
