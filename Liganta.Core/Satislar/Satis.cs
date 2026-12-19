using Liganta.Core.Urunler;
namespace Liganta.Core.Satislar;

public class Satis
{
    public const int SatisNoEnFazlaUzunluk = 30;

    private readonly List<SatisKalemi> _kalemler = [];
    private readonly List<Odeme> _odemeler = [];

    public Guid Id { get; private set; }

    public string SatisNo { get; private set; }

    public DateTime Tarih { get; private set; }

    public Guid KullaniciId { get; private set; }

    public Guid? HastaId { get; private set; }

    public Guid? ReceteId { get; private set; }

    public decimal Toplam { get; private set; }

    public bool CevrimdisiOlusturuldu { get; private set; }

    public SatisDurumu Durum { get; private set; }

    public DateTime? KapanisTarihi { get; private set; }

    public DateTime SonIslemZamani { get; private set; }

    public IReadOnlyList<SatisKalemi> Kalemler => _kalemler.AsReadOnly();

    public IReadOnlyList<Odeme> Odemeler => _odemeler.AsReadOnly();

    public decimal OdenenTutar => _odemeler.Sum(o => o.Tutar);

    public decimal KalanTutar => Toplam - OdenenTutar;

    public decimal KdvToplami => _kalemler.Sum(k => k.KdvTutari);

    public bool AcikMi => Durum == SatisDurumu.Acik;

    public bool TamamenOdendiMi => _kalemler.Count > 0 && KalanTutar == 0;

    public bool YarimKaldiMi => AcikMi && (_kalemler.Count > 0 || _odemeler.Count > 0);

    public bool AyrilmisKutusuVarMi => _kalemler.Any(k => k.KutuAyrildi);

    public bool KutulariBirakildiMi => AcikMi && _odemeler.Count > 0 && _kalemler.Any(k => k.KarekodluMu && !k.KutuAyrildi);

    public decimal KartlaOdenenTutar => _odemeler.Where(o => o.OdemeTipi == OdemeTipi.Kart).Sum(o => o.Tutar);

    public bool HareketsizMi(DateTime simdi) => AcikMi && simdi - SonIslemZamani >= YarimSatisKurallari.HareketsizlikSuresi;

    protected Satis()
    {
        SatisNo = null!;
    }

    public Satis(string satisNo, DateTime tarih, Guid kullaniciId, Guid? hastaId = null, Guid? receteId = null, bool cevrimdisiOlusturuldu = false)
    {
        if (string.IsNullOrWhiteSpace(satisNo) || satisNo.Trim().Length > SatisNoEnFazlaUzunluk)
        {
            throw new ArgumentException($"Satış numarası boş olamaz ve en fazla {SatisNoEnFazlaUzunluk} karakter olabilir.", nameof(satisNo));
        }
        if (kullaniciId == Guid.Empty)
        {
            throw new ArgumentException("Satışı yapan kullanıcı belirtilmelidir.", nameof(kullaniciId));
        }
        Id = Guid.NewGuid();
        SatisNo = satisNo.Trim();
        Tarih = tarih;
        KullaniciId = kullaniciId;
        HastaId = BosGuidKontrol(hastaId, nameof(hastaId));
        ReceteId = BosGuidKontrol(receteId, nameof(receteId));
        CevrimdisiOlusturuldu = cevrimdisiOlusturuldu;
        Durum = SatisDurumu.Acik;
        SonIslemZamani = tarih;
    }

    public void HastaAta(Guid? hastaId, DateTime? islemZamani = null)
    {
        AcikOlmali();
        HastaId = BosGuidKontrol(hastaId, nameof(hastaId));
        IslemYapildi(islemZamani);
    }

    public void IslemYapildi(DateTime? zaman)
    {
        if (zaman is { } deger && deger > SonIslemZamani)
        {
            SonIslemZamani = deger;
        }
    }

    public SatisKalemi KalemEkle(Guid urunId, string urunAdi, int miktar, decimal birimFiyat, int kdvOrani, Guid? karekodKutuId = null, decimal katilimPayi = 0, DateTime? islemZamani = null)
    {
        AcikOlmali();
        OdemeYokkenDegisebilir();
        if (karekodKutuId is { } kutuId && _kalemler.Any(k => k.KarekodKutuId == kutuId))
        {
            throw new SatisHatasi("Bu kutu zaten sepette. Aynı karekod iki kez okutuldu; başka bir kutu okutun.");
        }
        if (karekodKutuId is null)
        {
            var mevcut = _kalemler.FirstOrDefault(k => k.UrunId == urunId && !k.KarekodluMu && k.BirimFiyat == decimal.Round(birimFiyat, 2, MidpointRounding.AwayFromZero));
            if (mevcut is not null)
            {
                mevcut.MiktarDegistir(mevcut.Miktar + miktar);
                ToplamiGuncelle();
                IslemYapildi(islemZamani);
                return mevcut;
            }
        }
        var kalem = new SatisKalemi(Id, urunId, urunAdi, miktar, birimFiyat, kdvOrani, karekodKutuId, katilimPayi);
        _kalemler.Add(kalem);
        ToplamiGuncelle();
        IslemYapildi(islemZamani);
        return kalem;
    }

    public void KalemMiktariDegistir(Guid kalemId, int yeniMiktar, DateTime? islemZamani = null)
    {
        AcikOlmali();
        OdemeYokkenDegisebilir();
        KalemBul(kalemId).MiktarDegistir(yeniMiktar);
        ToplamiGuncelle();
        IslemYapildi(islemZamani);
    }

    public void KalemCikar(Guid kalemId, DateTime? islemZamani = null)
    {
        AcikOlmali();
        OdemeYokkenDegisebilir();
        _kalemler.Remove(KalemBul(kalemId));
        ToplamiGuncelle();
        IslemYapildi(islemZamani);
    }

    public void KutuAyriminiIsaretle(Guid kalemId, bool ayrildi, DateTime? islemZamani = null)
    {
        KalemBul(kalemId).KutuAyrildiOlarakIsaretle(ayrildi);
        IslemYapildi(islemZamani);
    }

    public bool KutuSatiriCikarilabilirMi => AcikMi && _odemeler.Count == 0;

    public void OdemeDogrula(OdemeTipi tip, decimal tutar)
    {
        AcikOlmali();
        if (_kalemler.Count == 0)
        {
            throw new SatisHatasi("Sepet boş. Önce ürün okutun ya da ekleyin, sonra ödeme alın.");
        }
        if (!Enum.IsDefined(tip))
        {
            throw new SatisHatasi("Ödeme tipi seçilmedi. Nakit, kart, veresiye ya da kurum seçin.");
        }
        if (tutar <= 0)
        {
            throw new SatisHatasi("Ödeme tutarı sıfırdan büyük olmalı. Tutarı yazın.");
        }
        if (decimal.Round(tutar, 2, MidpointRounding.AwayFromZero) > KalanTutar)
        {
            throw new SatisHatasi($"Ödeme kalan tutardan ({Para.Metin(KalanTutar)}) fazla. Nakitte para üstünü verin ve ödeme olarak kalan tutarı girin.");
        }
        if (tip == OdemeTipi.Veresiye && HastaId is null)
        {
            throw new SatisHatasi("Veresiye yazmak için önce hastayı seçin; borç onun hesabına yazılır.");
        }
        if (tip == OdemeTipi.Kurum && ReceteId is null)
        {
            throw new SatisHatasi("Kurum ödemesi yalnızca reçeteli satışta olur. Perakende satışta nakit, kart ya da veresiye seçin.");
        }
    }

    public Odeme OdemeEkle(OdemeTipi tip, decimal tutar, DateTime tarih, string? posOnayKodu = null)
    {
        OdemeDogrula(tip, tutar);
        var odeme = new Odeme(Id, tip, tutar, tarih, posOnayKodu);
        _odemeler.Add(odeme);
        IslemYapildi(tarih);
        return odeme;
    }

    public void Tamamla(DateTime tarih)
    {
        TamamlamaDenetle();
        Durum = SatisDurumu.Tamamlandi;
        KapanisTarihi = tarih;
        IslemYapildi(tarih);
    }

    public void TamamlamaDenetle()
    {
        AcikOlmali();
        if (_kalemler.Count == 0)
        {
            throw new SatisHatasi("Sepet boş; tamamlanacak satış yok.");
        }
        if (!TamamenOdendiMi)
        {
            throw new SatisHatasi($"Ödemesi tamamlanmadı. Kalan {Para.Metin(KalanTutar)} için ödeme alın.");
        }
    }

    public void IptalEt(DateTime tarih)
    {
        AcikOlmali();
        if (_odemeler.Any(o => o.OdemeTipi == OdemeTipi.Kart))
        {
            throw new SatisHatasi("Bu satışta kartla alınmış ödeme var. Önce POS cihazından iade yapın, sonra satışı iptal edin.");
        }
        Durum = SatisDurumu.IptalEdildi;
        KapanisTarihi = tarih;
        IslemYapildi(tarih);
    }

    public static decimal ParaUstu(decimal verilen, decimal odenecek) => Math.Max(0, verilen - odenecek);

    public override string ToString() => $"{SatisNo} ({Durum}, {Para.Metin(Toplam)})";

    private void ToplamiGuncelle() => Toplam = _kalemler.Sum(k => k.Tutar);

    private SatisKalemi KalemBul(Guid kalemId) =>
        _kalemler.FirstOrDefault(k => k.Id == kalemId)
        ?? throw new SatisHatasi("Bu satır sepette yok. Liste yenilenmiş olabilir; sepete tekrar bakın.");

    private void AcikOlmali()
    {
        if (!AcikMi)
        {
            var durum = Durum == SatisDurumu.Tamamlandi ? "tamamlandı" : "iptal edildi";
            throw new SatisHatasi($"{SatisNo} numaralı satış {durum}; değiştirilemez. Yeni satış başlatın.");
        }
    }

    private void OdemeYokkenDegisebilir()
    {
        if (_odemeler.Count > 0)
        {
            throw new SatisHatasi("Ödeme alındıktan sonra sepet değiştirilemez. Kalan tutarı alıp satışı tamamlayın ya da nakit ödemeyse satışı iptal edip yeniden başlatın.");
        }
    }

    private static Guid? BosGuidKontrol(Guid? deger, string parametre)
    {
        if (deger == Guid.Empty)
        {
            throw new ArgumentException("Boş Guid verilemez; değer yoksa null verilmelidir.", parametre);
        }
        return deger;
    }
}
