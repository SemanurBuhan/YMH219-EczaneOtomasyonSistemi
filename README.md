# Liganta — Eczane Otomasyon Sistemi

YMH219 Nesne Tabanlı Programlama dersi için hazırladığım dönem projesi. Eczanelerde reçete karşılama, stok takibi, satış, kasa, hasta ve veresiye işlerini yapan bir masaüstü programı. Reçeteleri SUT kurallarına göre kontrol ediyor ve yapay zeka ile kullanıcıya yardım ediyor.

## Teknolojiler

- .NET 10, C#
- DevExpress WinForms
- PostgreSQL, Entity Framework Core
- xUnit

## Çözüm yapısı

| Proje | İçerik |
|---|---|
| Liganta.Core | İlaç, stok, reçete gibi sınıflar ve programın kuralları |
| Liganta.Data | Veritabanı bağlantısı ve tablolar |
| Liganta.UI | Programın ekranları |
| Liganta.Tests | Testler |

## Kurulum

Programı kullanmak için Docker, .NET ya da PostgreSQL kurmak gerekmez; hepsi kurulum dosyasının içinde gelir. `Liganta-Kurulum-0.1.0.exe` dosyasına çift tıklarsın, yönetici izni istemez, masaüstüne ve Başlat menüsüne simge koyar. Dosyada yayıncı imzası olmadığı için Windows "bilinmeyen yayıncı" uyarısı gösterebilir.

- İlk açılışta program kendi veritabanını kurar ve iki seçenek gösterir. "Yeni eczane kur" boş bir eczane açar; stok, çalışan ve kasa için kısa bir başlangıç listesi çıkar. "Örnek verilerle dene" demo eczanesini yükler (yaklaşık 15 saniye). Sonraki açılışlar birkaç saniye sürer.
- Eczacı ürünlerini Stok ve ürünler > Dosyadan yükle ile Excel ya da CSV dosyasından toplu ekler. Boş şablon ve 1.200 ürünlük örnek dosya aynı pencereden indirilir.
- Kayıtlar `%LOCALAPPDATA%\Liganta` klasöründe durur ve yalnızca bu bilgisayardan erişilir. Veritabanı parolası ve TC şifreleme anahtarı ilk açılışta üretilir, Windows kullanıcısına özel şifreli dosyada saklanır.
- Program kaldırılırken kayıtların kalıp kalmayacağı sorulur. "Evet" denirse yeniden kurulunca kaldığı yerden açılır.
- Asistanın genel sorulara cevap vermesi için eczacı Ayarlar > Asistan bölümünden Groq anahtarını girer.

Kurulum dosyasını üretmek için Windows'ta .NET 10 SDK, DevExpress, Inno Setup 6, Visual Studio'nun C++ bileşeni ve açılmış PostgreSQL 17 Windows paketi gerekir:

```
powershell -ExecutionPolicy Bypass -File kurulum\kurulum-uret.ps1 -PostgreSql "<pgsql klasörü>"
```

## Özellikler

- Ürün ve stok: ürün kartı, karekodla mal kabul, ilk biten ilk çıkar, miad ve kritik stok listeleri, depo fiyat listesi onayı, stok sayımı, stokun kaç gün yeteceği ve sipariş önerisi (son 30 günün satışına göre), Excel ya da CSV dosyasından stok yükleme (önce kontrol, sonra onay; aynı dosya ikinci kez yüklenince stok artmaz), Excel ve PDF'e aktarma
- İTS ve karekod: programdaki stoğu İTS ile karşılaştırma (simülatörle), kırılan ya da bozulan kutuyu deaktive etme, okunmayan karekodları depoya iade için kaydetme
- Kullanıcılar ve giriş: ilk açılışta yeni eczane ya da örnek veri seçimi, "Kim çalışıyor?" girişi, yol gösteren hata mesajları ve geçici kilit, rol yetkileri, kullanıcı ekleme ve pasifleştirme, parola sıfırlama ve değiştirme, işlem kaydı, demo paneli
- Reçete karşılama: e-reçeteyi MEDULA'dan sorgulama (simülatörle), kutuları karekodla reçeteye eşleme, SUT'a göre katılım payı (reçete başı ve ilaç payı), MEDULA cevap vermezse reçetenin giden kutusunda beklemesi (girilen bilgi kaybolmaz, bağlantı dönünce sırayla gönderilir), aynı hastanın reçetelerini tek ödemede ve tek fişte toplama
- Perakende satış ve kasa: barkod ya da karekodla satış, nakit, kart ya da veresiye, satışa müşteri seçme, yarım kalan satış uyarısı, kasa açılışı, masraf, gün sonu sayımı ve kasa farkı
- Hastalar ve veresiye: hasta kaydı (TC kimlik numarası şifreli saklanır), düzenli kullanılan ilaçların bitiş listesi, SMS ile hatırlatma (simülatörle, hastanın izniyle, mesajda eczane adı yok), veresiye tahsilat ve hesap dökümü, tüm verinin ZIP olarak dışa aktarılması
- Asistan: üst çubuktaki Asistan düğmesi ya da F1 ile açılan yan panel; "nasıl yaparım" sorularına programdaki hazır rehberden adım adım cevap ve "Beni oraya götür" düğmesi (internet yokken de çalışır), stok, satış, reçete ve hasta sayıları için hazır sorgular (sayıları yapay zeka uydurmaz), reçetedeki SUT uyarısının sade açıklaması (kararı kural motoru verir), genel sorulara kısa cevap; kayıtlı hasta adı, TC ve telefon yapay zekaya gönderilmez
- Ana sayfa ve raporlar: bugünkü satış, kritik stok ve miad kartları, bekleyen işler (gönderilmeyen reçete, kapanmamış kasa, ilacı biten hasta, onay bekleyen SUT kuralı, veresiye); günlük satış özeti, en çok satan ürünler ve açık veresiye raporları
- Değiştirilemeyen işlem kaydı: her kayıt bir öncekinin SHA-256 özetini tutar (zincir), veritabanı değiştirmeyi ve silmeyi reddeder; "Zinciri doğrula" düğmesi, veritabanına girip kayıt değiştiren ya da silen olursa hangi kayıt olduğunu gösterir
- Masaüstü kurulumu: tek dosyayla yönetici izni istemeden kurulum, programla gelen veritabanı, ilerlemeyi gösteren açılış ekranı, beklenmedik kapanmadan sonra kendini toparlama
- SUT takibi: örnek SGK duyurusu ve Resmî Gazete ilanlarını tarayıp programın hazırladığı kuralı eczacı onayına sunma (yayımlanan değişiklik zaten yürürlüktedir; eczacı kuralı onaylar ya da kural hatalıysa bildirir ve düzeltilene kadar elle kontrol eder; onaylanmayan kural reçete kontrolüne girmez, eski reçeteler eski kurala göre kontrol edilir), yürürlükteki örnek kurallar listesi, SGK kesintilerini gerekçesiyle kaydetme ve aynı gerekçe tekrar edince kural önerisi

### Ürün aşamasına kalanlar

Bunlar bu sürümde yok ve menüde görünmez: SGK dönem faturası ve kurumlar ekranı, takas ve emanet defteri, Ctrl K ile her yerde arama, e-fatura XML'i üretme, telefondan salt okunur takip.

## Hasta TC anahtarı

Bu bölüm ve sonraki bölüm programı kaynak koddan çalıştıranlar içindir; kurulu program anahtarı kendisi üretir.

Hastaların TC kimlik numaraları veritabanında şifreli saklanır. Şifreleme anahtarını bilgisayarında bir kez User Secrets'a eklersin (anahtar koda ya da GitHub'a girmez). Önce 32 baytlık rastgele bir anahtar üretip base64 olarak yaz, sonra Liganta.UI klasöründe şunu çalıştır:

```
dotnet user-secrets set "Liganta:TcAnahtari" "<ANAHTAR>"
```

Anahtar tanımlı değilse program yine açılır; yalnızca TC numaralı hasta kaydedilirken uyarı verir. Anahtar değişirse eski kayıtların TC'si çözülemez, o yüzden yedeğini güvenli yerde tut.

## Asistan anahtarları

Asistan önce Groq'taki modeli dener; sınır dolar, hata verir ya da geç cevap verirse Gemini'ye geçer. Anahtarlar koda ya da GitHub'a girmez; Liganta.UI klasöründe bir kez şunları çalıştırırsın:

```
dotnet user-secrets set "Liganta:GroqAnahtari" "<ANAHTAR>"
dotnet user-secrets set "Liganta:GeminiAnahtari" "<ANAHTAR>"
```

Model adları `Liganta.UI/appsettings.json` içindeki `Liganta:Asistan` bölümünden değiştirilebilir. Anahtar yoksa ya da internet yoksa asistan yine açılır: hazır rehber ve hazır sorgular çalışır, yalnızca genel sorulara cevap veremez.

## Demo hesapları

"Örnek verilerle dene" ya da Ayarlar > Demo paneli > "Hazır demo verisine geç" seçilince program Kapitol Eczanesi'ni (Bismil/Diyarbakır) ve bu üç kullanıcıyı ekler. Bunlar yalnızca deneme içindir.

| Kullanıcı adı | Parola | Ad soyad | Rol |
|---|---|---|---|
| eczaci | Eczaci2026 | Yakup Buhan | Eczacı: her şeyi yapar |
| kalfa | Kalfa2026 | Oğuzhan Dereköylü | Kalfa: satış, reçete, mal kabul, stok |
| muhasebeci | Muhasebe2026 | Sevgül Ilgaztepe | Muhasebeci: SGK kesintileri, cari, kasa raporları, dışa aktarma |

### Demo stoğu

Demo stoğunda 1.000 ilaç ve 200 ilaç dışı ürün var. İlaç adları, barkodları, ATC kodları ve reçete türleri TİTCK'nın 15.12.2026 tarihli aktif ürünler listesinden seçildi (950 normal, 30 yeşil, 12 kırmızı, 4 mor, 4 turuncu reçeteli). İlaç dışı ürünlerin markaları uydurmadır. İlaç fiyatlarının çoğu güncel fiyat listesinden alındı, listede olmayanlar yaklaşık; ilaç dışı fiyatlar örnek. 5.000 TL'nin üstündeki ilaçlardan rafta en fazla bir kutu bulunur. Demo verisi son 90 günün satışlarıyla gelir (hafta içi yoğun, pazar sakin). Satışların yaklaşık yarısı reçetelidir: uydurma e-reçetelere bağlıdır, hasta ve kurum payı programın kendi hesabıyla bulunur. Demo verisinde bu reçeteler için de uydurma hastalar vardır, toplam 280 hasta; "Hazır demo verisine geç" bütün kayıtları silip bu verinin hepsini birkaç saniyede baştan yükler.

## Not

Projede gerçek hasta bilgisi yok, bütün veriler deneme amaçlı. MEDULA, İTS ve yazarkasa gerçek sistemlere bağlanmıyor; yerlerine onları taklit eden sınıflar kullanılıyor.
