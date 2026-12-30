<p align="center">
  <img src="docs/gorseller/liganta-amblem.png" alt="Liganta amblemi" width="96">
</p>

<h1 align="center">Liganta</h1>

<p align="center">
  Eczaneler için reçete, satış, stok, kasa ve hasta takibi yapan masaüstü otomasyon sistemi
</p>

<p align="center">
  <b>Demo videosu</b>
</p>

https://github.com/user-attachments/assets/06aa0ce6-f108-4f7c-b38a-80f493a0462d


<p align="center">
  <a href="https://github.com/SemanurBuhan/YMH219-EczaneOtomasyonSistemi/actions/workflows/derleme.yml"><img src="https://github.com/SemanurBuhan/YMH219-EczaneOtomasyonSistemi/actions/workflows/derleme.yml/badge.svg" alt="Derleme ve test durumu"></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/C%23-14-239120" alt="C# 14">
  <img src="https://img.shields.io/badge/DevExpress-WinForms%2026.1-FF7200" alt="DevExpress WinForms 26.1">
  <img src="https://img.shields.io/badge/PostgreSQL-17-4169E1" alt="PostgreSQL 17">
  <img src="https://img.shields.io/badge/s%C3%BCr%C3%BCm-0.1.0-12332F" alt="Sürüm 0.1.0">
</p>

<p align="center">
  <b>Proje raporu:</b> <a href="docs/rapor/NTP-Proje-Raporu-Semanur-Buhan.pdf">Liganta Eczane Otomasyon Sistemi (PDF)</a>
</p>



![Ana sayfa](docs/gorseller/ana-sayfa.png)

Fırat Üniversitesi Yazılım Mühendisliği bölümünde, YMH219 Nesne Tabanlı Programlama dersinin dönem projesi olarak geliştirdim. Programdaki özelliklerin çoğu, eczanelerle yaptığım görüşmelerde anlatılan sorunlardan çıktı.

> **Not:** Programdaki bütün hastalar, reçeteler ve satışlar uydurmadır. MEDULA, İTS, POS ve SMS gerçek sistemlere bağlı değildir, yerlerinde onları taklit eden simülatörler çalışır. SUT kuralları örnektir; gerçek kullanımdan önce güncel SUT metniyle doğrulanmalıdır.

## İçindekiler

- [Araştırma süreci](#araştırma-süreci)
- [Özellikler](#özellikler)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Kurulum](#kurulum)
- [Demo hesapları ve demo verisi](#demo-hesapları-ve-demo-verisi)
- [Kaynak koddan çalıştırma](#kaynak-koddan-çalıştırma)
- [Teknolojiler](#teknolojiler)
- [Mimari](#mimari)
- [Nesne yönelimli yapı](#nesne-yönelimli-yapı)
- [Arayüz: DevExpress ve Windows Forms](#arayüz-devexpress-ve-windows-forms)
- [Veritabanı](#veritabanı)
- [Yapay zekâ asistanı](#yapay-zekâ-asistanı)
- [Güvenlik ve kişisel veriler](#güvenlik-ve-kişisel-veriler)
- [Testler](#testler)
- [Alınan kararlar](#alınan-kararlar)
- [Yol planı](#yol-planı)
- [Bilinen sınırlar](#bilinen-sınırlar)
- [Kısaltmalar](#kısaltmalar)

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
| E02 | SUT değişiklikleri sürekli takip edilsin | yapıldı (geçmiş duyurularla) |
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
- **SUT takibi:** Yeni duyurunun asistanda haber verilmesi, değişikliklerin özeti, eczacı onayıyla yürürlüğe giren kural, kesinti kaydı ve kural önerisi.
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

## Ekran görüntüleri

| Reçete karşılama | MEDULA yokken giden kutusu |
|---|---|
| ![Reçete karşılama](docs/gorseller/recete-acik.png) | ![Giden kutusu](docs/gorseller/recete-giden-kutusu.png) |

| Perakende satış | Stok ve ürünler |
|---|---|
| ![Perakende satış](docs/gorseller/satis.png) | ![Stok ve ürünler](docs/gorseller/stok.png) |

| Asistan yeni SUT duyurularını haber veriyor |
|---|
| ![Asistanın SUT duyurusu mesajı](docs/gorseller/asistan-sut-duyurusu.png) |

| SUT takibi | İTS karşılaştırma |
|---|---|
| ![SUT takibi](docs/gorseller/sut-takibi.png) | ![İTS karşılaştırma](docs/gorseller/its-karsilastirma.png) |

| Hastalar ve veresiye | Değiştirilen kaydın bulunması |
|---|---|
| ![Hastalar](docs/gorseller/hastalar.png) | ![İşlem kaydı zinciri](docs/gorseller/rapor-zincir-kirik.png) |

| Asistan | Karanlık görünüm |
|---|---|
| ![Asistan](docs/gorseller/asistan-sorgu.png) | ![Karanlık görünüm](docs/gorseller/recete-karanlik.png) |

## Kurulum

Programı kullanmak için .NET, Docker ya da PostgreSQL kurmak gerekmez, hepsi kurulum dosyasının içindedir. Windows 10 (1809) ve sonrası 64 bit bir bilgisayar yeterlidir.

1. `Liganta-Kurulum-0.1.0.exe` dosyasına çift tıklayın. Yönetici izni istemez. Dosya repoda yer almaz, nasıl üretileceği [Kaynak koddan çalıştırma](#kaynak-koddan-çalıştırma) bölümünün sonunda yazıyor.
2. Dosyanın yayıncı imzası olmadığı için Windows uyarı gösterebilir. "Ek bilgi" ve "Yine de çalıştır" seçilir.
3. Kurulum bitince masaüstündeki Liganta simgesini açın. İlk açılışta veritabanı hazırlandığı için yarım dakika kadar sürer, sonrakiler birkaç saniyedir.
4. İki seçenekten birini seçin:
   - **Yeni eczane kur:** Boş bir eczane açar. Stok, çalışan ve kasa için kısa bir başlangıç listesi çıkar.
   - **Örnek verilerle dene:** Hazır demo eczanesini yükler.

Kayıtlar `%LOCALAPPDATA%\Liganta` klasöründe durur. Program kaldırılırken kayıtların silinip silinmeyeceği sorulur.

## Demo hesapları ve demo verisi

Bu hesaplar yalnızca deneme içindir, "Örnek verilerle dene" seçilince oluşur.

| Rol | Kullanıcı adı | Parola | Yapabildikleri |
|---|---|---|---|
| Eczacı | `eczaci` | `Eczaci2026` | Her şey |
| Kalfa | `kalfa` | `Kalfa2026` | Satış, reçete, mal kabul, stok, sayım, ürün kartı, hastalar, sipariş önerisi |
| Muhasebeci | `muhasebeci` | `Muhasebe2026` | SGK kesintileri, veresiye, kasa raporları, raporlar, dışa aktarma, stok görüntüleme |

- 1.000 ilaç ve 200 ilaç dışı ürün vardır. İlaç adları, barkodları ve ATC kodları TİTCK'nın 15.12.2026 tarihli listesinden alındı.
- İlaçların 928'inin fiyatı güncel fiyat listesindendir, 72'sininki yaklaşıktır. İlaç dışı ürünlerin markaları uydurma, fiyatları örnektir.
- 280 uydurma hasta ve 90 günlük satış geçmişi gelir. Satışların yaklaşık yarısı reçetelidir.
- Ayarlar > Demo paneli, MEDULA, İTS, POS ve SMS'in onay, ret, çökme ya da kilitlenme durumunu seçtirir.

## Kaynak koddan çalıştırma

Gerekenler: Windows, Visual Studio 2026, .NET 10 SDK, DevExpress 26.1 (lisanslı ya da deneme), PostgreSQL 17.

```bash
git clone https://github.com/SemanurBuhan/YMH219-EczaneOtomasyonSistemi.git
cd YMH219-EczaneOtomasyonSistemi/Liganta.UI
dotnet user-secrets set "ConnectionStrings:Liganta" "<BAĞLANTI>"
dotnet user-secrets set "Liganta:TcAnahtari" "<ANAHTAR>"
dotnet run
```

| Ayar | Zorunlu mu | Açıklama |
|---|---|---|
| `ConnectionStrings:Liganta` | evet | PostgreSQL bağlantı cümlesi. Tablolar ilk açılışta kendiliğinden oluşur. |
| `Liganta:TcAnahtari` | hayır | 32 baytlık rastgele anahtar, base64 yazılır. Yoksa T.C. numaralı hasta kaydedilemez. Anahtar değişirse eski numaralar çözülemez, yedeğini saklayın. |
| `Liganta:GroqAnahtari` | hayır | Asistanın genel sorulara cevap vermesi için |
| `Liganta:GeminiAnahtari` | hayır | Groq cevap vermezse kullanılan yedek |

Bu bilgiler koda ya da GitHub'a girmez. Kurulu program bağlantı bilgisini ve T.C. anahtarını kendisi üretir, asistan anahtarı Ayarlar > Asistan bölümünden girilir.

<details>
<summary><b>Kurulum dosyasını üretme</b></summary>

.NET 10 SDK, DevExpress, Inno Setup 6, Visual Studio'nun C++ bileşeni ve açılmış PostgreSQL 17 Windows paketi gerekir.

```powershell
powershell -ExecutionPolicy Bypass -File kurulum\kurulum-uret.ps1 -PostgreSql "<pgsql klasörü>"
```

</details>

## Teknolojiler

| Alan | Araç |
|---|---|
| Dil ve ortam | C# 14, .NET 10, Visual Studio 2026 |
| Arayüz | DevExpress WinForms 26.1.5 |
| Veritabanı | PostgreSQL 17, Entity Framework Core 10, Npgsql, EFCore.NamingConventions |
| Yapay zekâ | Microsoft.Extensions.AI, Groq (`openai/gpt-oss-120b`), yedek Gemini (`gemini-3.8-flash`) |
| Bağımlılık enjeksiyonu | Microsoft.Extensions.DependencyInjection |
| Test | xUnit, coverlet, SQLite (bellek içi) ve gerçek PostgreSQL |
| Demo verisi | Bogus |
| Sürekli entegrasyon | GitHub Actions |
| Kurulum | Inno Setup 6 |

## Mimari

Çözüm dört projeden oluşur. İş kuralları `Liganta.Core` içindedir ve Core hiçbir projeye bağlı değildir. Arayüz ve veritabanı Core'daki arayüzler (interface) üzerinden konuşur.

```mermaid
flowchart TB
    UI["<b>Liganta.UI</b><br/>ekranlar, sunucular, tema"]
    CORE["<b>Liganta.Core</b><br/>varlıklar, servisler, SUT motoru,<br/>asistan, simülatörler, arayüzler"]
    DATA["<b>Liganta.Data</b><br/>repository, eşlemeler, migration"]
    DB[("PostgreSQL 17")]
    TEST["<b>Liganta.Tests</b>"]
    AI["Groq, yedek Gemini"]
    UI --> CORE
    UI --> DATA
    DATA --> CORE
    DATA --> DB
    TEST --> CORE
    TEST --> DATA
    CORE -. IChatClient .-> AI
```

| Klasör | İçerik |
|---|---|
| [`Liganta.Core`](Liganta.Core) | `Urunler`, `Stok`, `Satislar`, `Receteler`, `Sut`, `Kasalar`, `Cariler`, `Hastalar`, `Its`, `Asistan`, `DisSistemler`, `Kimlik`, `Denetim` |
| [`Liganta.Data`](Liganta.Data) | `Repolar`, `Eslemeler`, `Migrations`, `Demo`, `YerelSunucu` |
| [`Liganta.UI`](Liganta.UI) | `Ekranlar`, `Menu`, `UstCubuk`, `Tema`, `Pencere`, `Asistan`, `Uygulama`, `Ortak` |
| [`Liganta.Tests`](Liganta.Tests) | Birim testleri, PostgreSQL testleri, sahte sınıflar |
| [`kurulum`](kurulum) | Inno Setup betiği ve kurulum dosyasını üreten PowerShell betiği |

Ekranlarda **MVP** (Model, View, Presenter) deseni var. Ekran yalnızca gösterir, ne yapılacağına "Sunucu" sınıfı karar verir. Örneğin [`SatisEkrani`](Liganta.UI/Ekranlar/PerakendeSatis/SatisEkrani.cs), [`ISatisGorunumu`](Liganta.UI/Ekranlar/PerakendeSatis/ISatisGorunumu.cs) arayüzünü uygular; [`SatisSunucusu`](Liganta.UI/Ekranlar/PerakendeSatis/SatisSunucusu.cs) ekranı yalnızca bu arayüzden tanır.

Bir reçetenin izlediği yol:

```mermaid
sequenceDiagram
    actor K as Eczacı ya da kalfa
    participant E as Reçete ekranı
    participant S as ReceteServisi
    participant M as SutKuralMotoru
    participant G as Giden kutusu
    participant D as MEDULA
    K->>E: E-reçete numarasını yazar
    E->>S: Reçeteyi sorgular
    S->>D: E-reçete isteği (en çok 20 sn)
    D-->>S: Reçete
    S->>M: Her ilacı kontrol et
    M-->>E: Uygun, uyarı ya da risk ve gerekçesi
    K->>E: Kutuların karekodunu okutur
    E->>S: Gönder
    S->>G: Reçeteyle birlikte kaydet
    G->>D: Gönder
    alt cevap geldi
        D-->>E: Provizyon numarası ya da ret nedeni
    else cevap yok
        G-->>E: Beklemede, bağlantı dönünce yeniden denenir
    end
```

## Nesne yönelimli yapı

| Kavram | Projedeki yeri |
|---|---|
| Kapsülleme | [`StokPartisi`](Liganta.Core/Stok/StokPartisi.cs): miktar yalnızca `Ekle` ve `Dus` metotlarıyla değişir |
| Kalıtım | [`Urun`](Liganta.Core/Urunler/Urun.cs) → [`Ilac`](Liganta.Core/Urunler/Ilac.cs), [`IlacDisiUrun`](Liganta.Core/Urunler/IlacDisiUrun.cs) |
| Çok biçimlilik | `KarekodTakibiGerekir` ilaçta `true`, ilaç dışı üründe `false` döner |
| Soyut sınıf | [`SutKuralDegerlendirici`](Liganta.Core/Sut/Degerlendiriciler/SutKuralDegerlendirici.cs) ve ondan türeyen 10 değerlendirici |
| Arayüz | `IPosServisi`, `IMedulaServisi`, `IStokServisi`, `IUrunRepository` ve diğerleri (Core'da 90 arayüz) |
| Generic ve koleksiyon | [`SutKuralMotoru`](Liganta.Core/Sut/SutKuralMotoru.cs) içinde `Dictionary<SutKuralTipi, ISutKuralDegerlendirici>` |
| Hata yönetimi | [`StokHatasi`](Liganta.Core/Stok/Hatalar/StokHatasi.cs) ve alt sınıfları |
| Değer nesnesi | [`Barkod`](Liganta.Core/Urunler/Barkod.cs): kontrol hanesi yanlış numara kabul etmez |

Kullanılan tasarım desenleri: repository, dekoratör ([`ZamanAsimliPosServisi`](Liganta.Core/DisSistemler/ZamanAsimliPosServisi.cs)), strateji ve şablon metot (SUT değerlendiricileri), giden kutusu ([`GidenKutusuGondericisi`](Liganta.UI/Uygulama/GidenKutusuGondericisi.cs)), bağımlılık enjeksiyonu ([`UygulamaKokunu`](Liganta.UI/Uygulama/UygulamaKokunu.cs)).

```mermaid
classDiagram
    class Urun {
        <<abstract>>
        +string Ad
        +Barkod Barkod
        +decimal SatisFiyati
        +bool KarekodTakibiGerekir*
        +FiyatGuncelle(decimal)
    }
    class Ilac {
        +string EtkenMadde
        +string AtcKodu
        +ReceteTuru ReceteTuru
    }
    class IlacDisiUrun {
        +UrunKategorisi Kategori
        +string Marka
    }
    class StokPartisi {
        +DateOnly SonKullanmaTarihi
        +int Miktar
        +Ekle(int)
        +Dus(int)
    }
    class KarekodKutu {
        +string SeriNo
        +KarekodKutuDurumu Durum
        +SatisaCik(DateTime)
    }
    Urun <|-- Ilac
    Urun <|-- IlacDisiUrun
    Urun "1" --> "*" StokPartisi
    StokPartisi "1" --> "*" KarekodKutu
```

## Arayüz: DevExpress ve Windows Forms

| DevExpress sınıfı | Nerede | Kullanılan üyeler |
|---|---|---|
| `GridControl`, `GridView`, `GridColumn` | Bütün listeler | `DataSource`, `RowCellStyle`, `CustomDrawCell`, `RowCellClick`, `GetFocusedRow`, `RefreshData` |
| `XtraForm` | Ana pencere ve bütün pencereler | `AllowFormSkin = false`, çerçeveyi [`PencereCercevesi`](Liganta.UI/Pencere/PencereCercevesi.cs) çizer |
| `TextEdit`, `MemoEdit`, `SpinEdit` | Arama, okutma, tutar ve metin alanları | `EditValueChanged`, `Properties.NullValuePrompt`, `MinValue`, `MaxValue` |
| `ComboBoxEdit`, `DateEdit` | Rol, dönem, neden, tarih | `Properties.Items`, `TextEditStyle` |
| `CheckButton`, `CheckEdit`, `RadioGroup` | Ödeme türü, stok filtreleri, ürün türü | `CheckedChanged` |
| `RepositoryItemMemoEdit`, `RepositoryItemSpinEdit`, `RepositoryItemCheckEdit` | Tablo hücresi içi düzenleme | `GridColumn.ColumnEdit`, `OptionsView.RowAutoHeight` |
| `XtraTabControl` | Sipariş ve alım | `TabPages` |
| `LayoutControl`, `SplitContainerControl` | Ürün kartı, stok, sayım, fiyat onayı | Alanları pencere boyuna göre yerleştirir |
| `DXErrorProvider` | [`UrunKartiFormu`](Liganta.UI/Ekranlar/UrunKarti/UrunKartiFormu.cs) | `SetError` |
| `HtmlContentControl` | Üst çubuktaki durum rozetleri | HTML ve CSS şablonu ([`UstCubukSablonu`](Liganta.UI/UstCubuk/UstCubukSablonu.cs)) |
| `MarqueeProgressBarControl` | Açılış ekranı, kart bekleme | Süresi belli olmayan iş |
| `XtraMessageBox`, `XtraMessageBoxArgs` | Uyarı ve onaylar | `Showing` olayıyla Türkçe düğmeler ([`MesajDugmeleri`](Liganta.UI/Ortak/MesajDugmeleri.cs)) |
| `UserLookAndFeel`, `SvgPalette` | Aydınlık ve karanlık tema | `SetSkinStyle(SkinStyle.WXI)`, `CustomSvgPalettes` ([`TemaYoneticisi`](Liganta.UI/Tema/TemaYoneticisi.cs)) |
| `PrintingSystem`, `PrintableComponentLink` | PDF çıktısı | `CreateDocument`, `ExportToPdf` ([`ListeDisaAktarici`](Liganta.UI/Ortak/ListeDisaAktarici.cs)) |
| `XlsxExportOptionsEx` | Excel çıktısı | `GridControl.ExportToXlsx` |

Windows Forms tarafında ekranlar birer `UserControl`'dür. Kısayollar `ProcessCmdKey`, elle çizilen menü ve düğmeler `OnPaint` ve `TextRenderer`, pencere çerçevesi `WndProc`, yerleşim `TableLayoutPanel` ve `FlowLayoutPanel` ile yapıldı. Beklenmeyen hatalar `Application.ThreadException` ile yakalanır, program kapanmaz.

## Veritabanı

9 şema, 30 tablo, 45 yabancı anahtar ve 22 migration vardır. Tablo yapısı koddan (code first) üretilir.

```mermaid
erDiagram
    direction LR
    URUNLER ||--o{ PARTILER : "partileri"
    PARTILER ||--o{ KAREKOD_KUTULARI : "kutuları"
    PARTILER ||--o{ STOK_HAREKETLERI : "hareketleri"
    KAREKOD_KUTULARI ||--o{ ITS_BILDIRIMLERI : "bildirilir"
    HASTALAR ||--o{ RECETELER : "reçeteleri"
    HASTALAR ||--o{ CARI_HESAPLAR : "veresiyesi"
    HASTALAR ||--o{ KRONIK_ILACLAR : "düzenli ilaçları"
    RECETELER ||--o{ RECETE_KALEMLERI : "ilaçları"
    RECETE_KALEMLERI ||--o{ ESLENEN_KUTULAR : "verilen kutular"
    SATISLAR ||--o{ SATIS_KALEMLERI : "satırları"
    SATISLAR ||--o{ ODEMELER : "ödemeleri"
    SATISLAR |o--o{ RECETELER : "tek ödemede"
    KASA_OTURUMLARI ||--o{ KASA_HAREKETLERI : "hareketleri"
    SUT_KURALLARI |o--o{ KESINTI_KAYITLARI : "ilgili kural"
```

| Şema | Tablolar |
|---|---|
| `katalog` | urunler |
| `stok` | partiler, karekod_kutulari, hareketler |
| `its` | bildirimler, bozuk_karekodlar, deaktivasyonlar, karsilastirmalar, simulator_kutulari |
| `satis` | satislar, satis_kalemleri, odemeler, kasa_oturumlari, kasa_hareketleri |
| `cari` | hastalar, hesaplar, hareketler, kronik_ilaclar |
| `recete` | receteler, recete_kalemleri, eslenen_kutular, raporlar |
| `kural` | sut_kurallari, sut_duyurulari, kesinti_kayitlari |
| `mesaj` | giden_mesajlar, sms_kuyrugu |
| `kimlik` | kullanicilar, denetim_kayitlari, eczane |

- Tutarlar `numeric(18,2)`, olay zamanları `timestamptz`, miad `date` türündedir.
- `Ilac` ve `IlacDisiUrun` aynı tabloda durur, `tur` sütunu ayırır.
- Yabancı anahtarlar `RESTRICT`'tir. Kayıt silmek yerine pasifleştirilir.
- SUT kuralının koşulları her kural türünde farklı olduğu için `jsonb` sütunundadır.
- Aynı kaydı iki kişi değiştirirse PostgreSQL'in `xmin` değeriyle ikincisi uyarılır. Birbirini ezebilecek işler advisory lock ile sıraya girer ([`PostgreSqlSiraliIslem`](Liganta.Data/Isler/PostgreSqlSiraliIslem.cs)).
- Ürün ve hasta araması `pg_trgm` indeksiyle, Türkçe harflere duyarsız çalışır.

İndekslerin etkisi, 1 milyon kutu ve 504 bin satışlık ayrı bir test veritabanında ölçüldü:

| Sorgu | İndeksli | İndekssiz |
|---|---:|---:|
| Karekodla kutu bulma | 0,013 ms | 20,3 ms |
| Ürün adıyla arama | 0,17 ms | 84,7 ms |
| Hasta adıyla arama | 0,40 ms | 61,9 ms |
| Son 7 günün satışları | 0,55 ms | 32,4 ms |
| En çok satan 50 ürün (7 gün) | 14,4 ms | 85,4 ms |

## Yapay zekâ asistanı

1. Soru önce programdaki hazır rehberde aranır ([`NasilYaparimRehberi`](Liganta.Core/Asistan/NasilYaparimRehberi.cs)). "Nasıl yaparım" sorularının cevabı oradan gelir, internet gerekmez.
2. Stok, satış, reçete ya da hasta sayısı sorulursa model yalnızca on iki hazır sorgudan birini seçer. Sayıyı veritabanı verir, model üretmez.
3. SUT uyarısında kararı kural motoru verir, model yalnızca sade bir dille açıklar.
4. Model SQL yazmaz ve veritabanına erişmez.
5. Gönderilen metinden T.C. numarası, telefon ve kayıtlı hasta adı silinir ([`KisiselVeriMaskeleyici`](Liganta.Core/Asistan/KisiselVeriMaskeleyici.cs)).
6. Groq cevap vermezse Gemini denenir ([`YedekliSohbetIstemcisi`](Liganta.Core/Asistan/YedekliSohbetIstemcisi.cs)). İkisi de yoksa rehber ve hazır sorgular çalışmaya devam eder.

## Güvenlik ve kişisel veriler

- Parolalar PBKDF2 ile, 600.000 tekrarlı özet olarak saklanır ([`Pbkdf2ParolaOzetleyici`](Liganta.Core/Kimlik/Pbkdf2ParolaOzetleyici.cs)). Beş hatalı girişte hesap 5 dakika kilitlenir.
- T.C. kimlik numarası AES-GCM ile şifrelenir ([`TcKoruyucu`](Liganta.Core/Hastalar/TcKoruyucu.cs)).
- Yetki hem menüde hem servis katmanında denetlenir.
- Kullanıcı işlem kaydında her satır bir öncekinin SHA-256 özetini taşır. Veritabanı güncellemeyi ve silmeyi reddeder, "Zinciri doğrula" değiştirilen satırı bulur ([`DenetimZinciriServisi`](Liganta.Core/Denetim/DenetimZinciriServisi.cs)).
- Hata günlüğünde parola, bağlantı bilgisi, T.C. numarası, telefon ve e-posta maskelenir.
- SMS yalnızca izin veren hastaya gider, metinde eczane ve ilaç adı geçmez.
- Repoda gerçek hasta verisi, parola ya da API anahtarı yoktur.

## Testler

2.055 otomatik test vardır. Bir kısmı sahte sınıflarla, bir kısmı gerçek PostgreSQL üzerinde çalışır.

```bash
dotnet test --filter "Kategori!=PostgreSql"
```

PostgreSQL testleri için `LIGANTA_TEST_BAGLANTI` ortam değişkenine bağlantı cümlesi yazılır. `LIGANTA_TEST_KULTUR=tr-TR` bütün testleri Türkçe bölge ayarıyla çalıştırır, çünkü Türkçedeki ı ve i harfleri metin işlemlerini bozabiliyor.

Her gönderimde [GitHub Actions](.github/workflows/derleme.yml) iki iş çalıştırır: Windows'ta derleme ve testler, Linux'ta PostgreSQL 17 ile bütün testler. İkisi de iki ayrı bölge ayarında çalışır.

## Alınan kararlar

| Karar | Neden |
|---|---|
| SUT kuralı kodda değil veritabanında | SUT sık değişiyor; eski reçete eski kurala göre kontrol edilmeli |
| Kararı yapay zekâ değil kural motoru veriyor | Görüştüğüm eczacı, yapay zekâlı rapor kontrolünün karmaşık raporlarda hata yaptığını söyledi |
| Önce kaydet, sonra gönder (giden kutusu) | MEDULA kesilince girilen bilgi kaybolmamalı |
| Mikroservis yerine tek çözüm, dört katman | Tek eczane ve tek bilgisayar için yeterli, dönem süresine uygun |
| PostgreSQL | Ücretsiz; `jsonb`, `pg_trgm` ve advisory lock hazır geliyor |
| Veritabanı programla birlikte geliyor | Eczacı Docker ya da veritabanı kurmakla uğraşmamalı |
| Dış sistemler arayüz arkasında | Gerçek bağlantı gelince yalnızca simülatör sınıfı değişecek |

## Yol planı

- [x] Ürün, stok ve karekodla mal kabul
- [x] Kullanıcılar, roller ve giriş
- [x] Satış, kasa ve veresiye
- [x] Hastalar, düzenli ilaç takibi ve SMS hatırlatması
- [x] Reçete karşılama, giden kutusu ve SUT kural motoru
- [x] Asistan ve SUT takibi
- [x] İTS karşılaştırma, raporlar ve işlem kaydı zinciri
- [x] Kurulum dosyası
- [ ] SGK dönem faturası ve kurumlar ekranı
- [ ] Takas ve emanet defteri
- [ ] Her yerde arama (Ctrl K)
- [ ] E-fatura XML dosyası
- [ ] Telefondan salt okunur takip (E15)
- [ ] Gerçek MEDULA, İTS, POS ve SMS bağlantıları
- [ ] Birden çok kasa ve şube için merkezi sunucu

## Bilinen sınırlar

- Dış sistemler simülatör olduğu için program gerçek bir eczanede henüz kullanılamaz.
- SUT duyuruları, Resmî Gazete'de daha önce yayımlanmış 11 değişiklik ile bir örnek duyurudur; programa kayıtlıdır. Program Resmî Gazete ve SGK sitelerine henüz bağlanmıyor.
- SUT kuralları ve etkileşim listesi örnektir.
- Yalnızca 64 bit Windows'ta çalışır.
- Kurulum dosyası imzalı değildir.
- Otomatik karşılaştırma ve gönderimler yalnızca program açıkken çalışır.
- Yapay zekânın yazdığı açıklama ara sıra hatalı olabilir, bu yüzden programın kendi uyarısı da yanında gösterilir.

## Kısaltmalar

| Kısaltma | Anlamı |
|---|---|
| SUT | Sağlık Uygulama Tebliği, SGK'nın hangi ilacı hangi koşulda ödediğini belirler |
| MEDULA | SGK'nın reçete ve provizyon sistemi |
| İTS | İlaç Takip Sistemi, her kutuyu üretimden hastaya kadar izler |
| TİTCK | Türkiye İlaç ve Tıbbi Cihaz Kurumu |
| Miad | Son kullanma tarihi |

## Hazırlayan

**Semanur Buhan**, Fırat Üniversitesi, Yazılım Mühendisliği

Geliştirme sürecinde yapay zekâ araçlarından yararlanıldı, ayrıntısı proje raporunda anlatıldı.
