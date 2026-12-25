<p align="center">
  <img src="docs/gorseller/liganta-amblem.png" alt="Liganta amblemi" width="96">
</p>

<h1 align="center">Liganta</h1>

<p align="center">
  Eczaneler için reçete, satış, stok, kasa ve hasta takibi yapan masaüstü otomasyon sistemi
</p>

<p align="center">
  <a href="https://github.com/SemanurBuhan/YMH219-EczaneOtomasyonSistemi/actions/workflows/derleme.yml"><img src="https://github.com/SemanurBuhan/YMH219-EczaneOtomasyonSistemi/actions/workflows/derleme.yml/badge.svg" alt="Derleme ve test durumu"></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/C%23-14-239120" alt="C# 14">
  <img src="https://img.shields.io/badge/DevExpress-WinForms%2026.1-FF7200" alt="DevExpress WinForms 26.1">
  <img src="https://img.shields.io/badge/PostgreSQL-17-4169E1" alt="PostgreSQL 17">
  <img src="https://img.shields.io/badge/s%C3%BCr%C3%BCm-0.1.0-12332F" alt="Sürüm 0.1.0">
</p>

![Ana sayfa](docs/gorseller/ana-sayfa.png)

Fırat Üniversitesi Yazılım Mühendisliği bölümünde, YMH219 Nesne Tabanlı Programlama dersinin dönem projesi olarak geliştirdim. Programdaki özelliklerin çoğu, eczanelerle yaptığım görüşmelerde anlatılan sorunlardan çıktı.

> **Not:** Programdaki bütün hastalar, reçeteler ve satışlar uydurmadır. MEDULA, İTS, POS ve SMS gerçek sistemlere bağlı değildir, yerlerinde onları taklit eden simülatörler çalışır. SUT kuralları örnektir; gerçek kullanımdan önce güncel SUT metniyle doğrulanmalıdır.

## Araştırma süreci

| Aşama | Zaman | Ne yapıldı |
|---|---|---|
| 1. Görüşmeler ve araştırma | ekim | Diyarbakır'daki Kapitol Eczanesi ile 3 Ekim'de 23 dakikalık kayıtlı görüşme yapıldı, dört eczaneyle daha konuşuldu. Diğer eczanelerin adlarını gizlilik için yazmadım. |
| 2. İstek listesi | görüşmelerin ardından | Beş eczacının ortak istekleri 21 maddede toplandı ve E01–E21 diye numaralandı. |
| Ara | kasım | Vize sınavları 9 Kasım'da başlayınca projeye ara verildi. |
| 3. Ön hazırlık | 24 Kasım – 10 Aralık | Kullanılan eczane programları incelendi, DevExpress denendi, ekranlar ve proje planı hazırlanmaya başlandı. |
| 4. Kararlar | 11–14 Aralık | Teknolojiler, mimari, veritabanı ve ekran tasarımı kesinleştirildi. |
| 5. Geliştirme | 14–24 Aralık | Program yazıldı ve test edildi. |
| 6. Teslim | 25–30 Aralık | README, rapor, tanıtım videosu ve sunum. |

Görüşmelerde en çok anlatılan sorunlar ve programdaki karşılıkları:

| Sorun | Liganta'nın çözümü |
|---|---|
| MEDULA çökünce iş duruyor | Reçete önce kaydedilir, giden kutusunda bekler, bağlantı dönünce kendiliğinden gönderilir |
| SUT sık değişiyor, takip edilemiyor | Kurallar tarihleriyle saklanır, her ilaç reçete tarihindeki kurala göre kontrol edilir |
| POS beklerken program kilitleniyor | Ödeme arka planda beklenir, 30 saniyede cevap gelmezse kesilir |
| Aynı hastanın üç reçetesi ayrı hesaplanıyor | Tek ödeme ve tek fiş |
| Stok ile İTS tutmuyor | Yarım kalan satış uyarısı ve günlük otomatik karşılaştırma |
| İlaç dışı ürünlerin fiyatı geç işleniyor | Depo listesi eski fiyatlarla karşılaştırılır, onaylananlar topluca değişir |

<details>
<summary><b>21 isteğin tamamı ve durumları</b></summary>

| No | İstek | Durum |
|---|---|---|
| E01 | Reçete girilirken SUT'a uygunluk görünsün | yapıldı |
| E02 | SUT değişiklikleri sürekli takip edilsin | yapıldı (örnek duyurularla) |
| E03 | Kesinti gerekçeleri kaydedilsin | yapıldı |
| E04 | Yapay zekâ karar vermesin | yapıldı |
| E05 | İlaç ve besin etkileşimi, hastanın geçmişiyle birlikte kontrol edilsin | yapıldı |
| E06 | Uyarı kutusu büyüyüp küçülebilsin | yapıldı |
| E07 | Kontroller programı dondurmasın | yapıldı |
| E08 | POS beklerken program kilitlenmesin | yapıldı (simülatörle) |
| E09 | Aynı hastanın reçeteleri tek hesapta toplansın | yapıldı |
| E10 | MEDULA çökünce bilgi kaybolmasın | yapıldı (simülatörle) |
| E11 | Stok ile İTS tutsun | yapıldı (simülatörle) |
| E12 | Karekod okutma yavaşlamasın | yapıldı |
| E13 | İlacı bitecek hastalar görünsün | yapıldı |
| E14 | SMS isteğe bağlı olsun, eczane adı geçmesin | yapıldı (simülatörle) |
| E15 | Kayıtlara telefondan bakılsın | sonraki sürüm |
| E16 | Eczacı verisini ücretsiz alabilsin | yapıldı |
| E17 | Yeni fiyatlar kolay işlensin | yapıldı |
| E18 | "Şunu yapmak istiyorum" deyince yol gösterilsin | yapıldı |
| E19 | Az tıklama, kısayol tuşları, Excel ve PDF | yapıldı |
| E20 | Yeni çalışan programı kolay öğrensin | yapıldı |
| E21 | Kasa ve stok tutarlı olsun | yapıldı |

</details>

## Özellikler

- **Reçete karşılama:** E-reçete sorgulama, kutuları karekodla eşleme, SUT ve etkileşim kontrolü, katılım payı hesabı, elle reçete girişi, giden kutusu, tek ödemede birden çok reçete.
- **Perakende satış ve kasa:** Barkod ya da karekodla satış, nakit, kart ve veresiye, yarım kalan satış uyarısı, kasa açılışı, masraf, gün sonu sayımı ve kasa farkı.
- **Stok:** Ürün kartı, karekodla mal kabul, parti ve miad takibi, miadı yakın olanın önce satılması, sayım, sipariş önerisi, Excel ya da CSV dosyasından stok yükleme, fiyat listesi onayı.
- **İTS ve karekod:** Stok karşılaştırma, kutu deaktivasyonu, bozuk karekod kaydı.
- **Hastalar ve veresiye:** Düzenli kullanılan ilaçların bitiş takibi, kredi sınırı, tahsilat, hesap dökümü, izinli SMS hatırlatması.
- **SUT takibi:** Değişikliklerin özeti, eczacı onayıyla yürürlüğe giren kural, kesinti kaydı ve kural önerisi.
- **Raporlar:** Günlük satış özeti, en çok satanlar, açık veresiyeler, değiştirilemeyen kullanıcı işlem kaydı.
- **Asistan:** Nasıl yapılır rehberi, kayıtlardan cevaplanan sorular, SUT uyarısının sade açıklaması.
- **Kullanıcılar:** Eczacı, kalfa ve muhasebeci rolleri, yetki denetimi, hatalı girişte geçici kilit.
- **Genel:** Aydınlık ve karanlık görünüm, listelerde Excel ve PDF çıktısı, bütün verinin ZIP olarak alınması.

| Kısayol | İşi |
|---|---|
| F1 | Asistan |
| F2 | Arama ya da okutma kutusuna geç |
| F4, F5, F7 | Reçete karşıla, perakende satış, sipariş ve alım |
| F8 | Reçeteyi ya da satışı beklet |
| F9 | Gönder ya da ödemeyi al |
| F12 | Satışı iptal et |

### Ürün aşamasına kalanlar

Bunlar bu sürümde yok ve menüde görünmez: SGK dönem faturası ve kurumlar ekranı, takas ve emanet defteri, Ctrl K ile her yerde arama, e-fatura XML'i üretme, telefondan salt okunur takip.

## Ekran görüntüleri

| Reçete karşılama | MEDULA yokken giden kutusu |
|---|---|
| ![Reçete karşılama](docs/gorseller/recete-acik.png) | ![Giden kutusu](docs/gorseller/recete-giden-kutusu.png) |

| Perakende satış | Stok ve ürünler |
|---|---|
| ![Perakende satış](docs/gorseller/satis.png) | ![Stok ve ürünler](docs/gorseller/stok.png) |

| SUT takibi | İTS karşılaştırma |
|---|---|
| ![SUT takibi](docs/gorseller/sut-takibi.png) | ![İTS karşılaştırma](docs/gorseller/its-karsilastirma.png) |

| Hastalar ve veresiye | Değiştirilen kaydın bulunması |
|---|---|
| ![Hastalar](docs/gorseller/hastalar.png) | ![İşlem kaydı zinciri](docs/gorseller/rapor-zincir-kirik.png) |

| Asistan | Karanlık görünüm |
|---|---|
| ![Asistan](docs/gorseller/asistan-sorgu.png) | ![Karanlık görünüm](docs/gorseller/recete-karanlik.png) |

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
