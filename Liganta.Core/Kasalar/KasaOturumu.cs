using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Kasalar;

public class KasaOturumu
{
    public const int AciklamaEnFazlaUzunluk = 500;

    private readonly List<KasaHareketi> _hareketler = [];

    public Guid Id { get; private set; }

    public DateTime AcilisZamani { get; private set; }

    public Guid AcanKullaniciId { get; private set; }

    public decimal AcilisNakdi { get; private set; }

    public bool OtomatikAcildi { get; private set; }

    public DateTime? KapanisZamani { get; private set; }

    public Guid? KapatanKullaniciId { get; private set; }

    public decimal? SayilanNakit { get; private set; }

    public decimal? PosToplami { get; private set; }

    public string? KapanisAciklamasi { get; private set; }

    public IReadOnlyList<KasaHareketi> Hareketler => _hareketler.AsReadOnly();

    public bool AcikMi => KapanisZamani is null;

    public DateOnly AcilisGunu => TurkiyeSaati.Gun(AcilisZamani);

    public decimal NakitGirisToplami => Toplam(h => h.NakitMi && h.GirisMi && !h.Tur.SayimFarkiMi());

    public decimal NakitCikisToplami => Toplam(h => h.NakitMi && !h.GirisMi && !h.Tur.SayimFarkiMi());

    public decimal BeklenenNakit => AcilisNakdi + NakitGirisToplami - NakitCikisToplami;

    public decimal KasadakiNakit => AcilisNakdi + _hareketler.Where(h => h.NakitMi).Sum(h => h.IsaretliTutar);

    public decimal KartToplami => Toplam(h => !h.NakitMi);

    public decimal NakitSatisToplami => TurToplami(KasaHareketTuru.NakitSatis);

    public decimal KartSatisToplami => TurToplami(KasaHareketTuru.KartSatis);

    public decimal TahsilatToplami => Toplam(h => h.Tur.TahsilatMi());

    public decimal MasrafToplami => TurToplami(KasaHareketTuru.Masraf);

    public decimal ParaCekmeToplami => TurToplami(KasaHareketTuru.ParaCekme);

    public decimal ParaYatirmaToplami => TurToplami(KasaHareketTuru.ParaYatirma);

    public decimal? SayimFarki => SayilanNakit is { } sayilan ? sayilan - BeklenenNakit : null;

    public KasaFarkTuru FarkTuru => SayimFarki switch
    {
        null or 0 => KasaFarkTuru.Yok,
        > 0 => KasaFarkTuru.Fazla,
        _ => KasaFarkTuru.Eksik
    };

    public decimal FarkTutari => Math.Abs(SayimFarki ?? 0);

    public decimal? PosFarki => PosToplami is { } pos ? pos - KartToplami : null;

    protected KasaOturumu()
    {
    }

    public KasaOturumu(decimal acilisNakdi, Guid acanKullaniciId, DateTime acilisZamani, bool otomatikAcildi = false)
    {
        if (acanKullaniciId == Guid.Empty)
        {
            throw new ArgumentException("Kasayı açan kullanıcı belli olmalıdır.", nameof(acanKullaniciId));
        }
        var kurus = Para.Kurusa(acilisNakdi);
        if (kurus < 0)
        {
            throw new KasaHatasi("Açılış nakdi eksi olamaz. Çekmecedeki parayı sayıp girin; boşsa 0 yazın.");
        }
        if (!Para.SinirdaMi(kurus))
        {
            throw new KasaHatasi("Açılış nakdi izin verilen en büyük tutarı aşıyor.");
        }

        Id = Guid.NewGuid();
        AcilisNakdi = kurus;
        AcanKullaniciId = acanKullaniciId;
        AcilisZamani = acilisZamani;
        OtomatikAcildi = otomatikAcildi;
    }

    public bool OncekiGundenKaldiMi(DateOnly bugun) => AcikMi && AcilisGunu < bugun;

    public KasaHareketi HareketEkle(KasaHareketTuru tur, decimal tutar, DateTime zaman, Guid kullaniciId, string? aciklama = null, Guid? satisId = null, Guid? cariHesapId = null)
    {
        if (tur.SayimFarkiMi())
        {
            throw new KasaHatasi("Sayım farkı elle yazılmaz; gün sonunda sayılan nakit girilince kendiliğinden oluşur.");
        }
        AcikOlmali();
        if (zaman < AcilisZamani)
        {
            throw new KasaHatasi("Hareket zamanı kasanın açılışından önce olamaz.");
        }
        if (satisId is { } id && _hareketler.Any(h => h.SatisId == id && h.Tur == tur))
        {
            throw new KasaHatasi("Bu satışın ödemesi kasaya zaten yazılmış.");
        }
        var hareket = new KasaHareketi(Id, tur, tutar, zaman, kullaniciId, aciklama, satisId, cariHesapId);
        if (hareket.NakitMi && !hareket.GirisMi && hareket.Tutar > KasadakiNakit)
        {
            throw new KasaHatasi($"Kasada {Para.Metin(KasadakiNakit)} nakit var; {Para.Metin(hareket.Tutar)} çıkarılamaz. Tutarı kontrol edin.");
        }
        _hareketler.Add(hareket);
        return hareket;
    }

    public KasaHareketi? Kapat(decimal sayilanNakit, decimal? posToplami, DateTime zaman, Guid kullaniciId, string? aciklama = null)
    {
        AcikOlmali();
        if (kullaniciId == Guid.Empty)
        {
            throw new ArgumentException("Gün sonunu yapan kullanıcı belli olmalıdır.", nameof(kullaniciId));
        }
        if (zaman < AcilisZamani)
        {
            throw new KasaHatasi("Gün sonu zamanı kasanın açılışından önce olamaz.");
        }
        var sayilan = Para.Kurusa(sayilanNakit);
        if (sayilan < 0 || !Para.SinirdaMi(sayilan))
        {
            throw new KasaHatasi("Sayılan nakit eksi olamaz. Çekmecedeki parayı sayıp girin; boşsa 0 yazın.");
        }
        decimal? pos = posToplami is { } p ? Para.Kurusa(p) : null;
        if (pos is { } posDegeri && (posDegeri < 0 || !Para.SinirdaMi(posDegeri)))
        {
            throw new KasaHatasi("POS toplamı eksi olamaz. POS cihazının gün sonu fişindeki toplamı girin.");
        }
        string? temizAciklama = null;
        if (!string.IsNullOrWhiteSpace(aciklama))
        {
            temizAciklama = aciklama.Trim();
            if (temizAciklama.Length > AciklamaEnFazlaUzunluk)
            {
                throw new KasaHatasi($"Açıklama en fazla {AciklamaEnFazlaUzunluk} karakter olabilir.");
            }
        }

        var fark = sayilan - BeklenenNakit;
        KasaHareketi? farkHareketi = null;
        if (fark != 0)
        {
            var tur = KasaHareketTuruUzantilari.SayimFarkiTuru(fark);
            farkHareketi = new KasaHareketi(Id, tur, Math.Abs(fark), zaman, kullaniciId, temizAciklama ?? "Gün sonu sayımı", null, null);
            _hareketler.Add(farkHareketi);
        }
        SayilanNakit = sayilan;
        PosToplami = pos;
        KapanisAciklamasi = temizAciklama;
        KapatanKullaniciId = kullaniciId;
        KapanisZamani = zaman;
        return farkHareketi;
    }

    public bool SatisYazildiMi(Guid satisId) => _hareketler.Any(h => h.SatisId == satisId);

    private void AcikOlmali()
    {
        if (!AcikMi)
        {
            throw new KasaHatasi($"Bu kasa günü ({AcilisGunu:dd.MM.yyyy}) kapatıldı; kapanmış güne hareket yazılamaz. Yeni kasa açın.");
        }
    }

    private decimal Toplam(Func<KasaHareketi, bool> kosul) => _hareketler.Where(kosul).Sum(h => h.Tutar);

    private decimal TurToplami(KasaHareketTuru tur) => Toplam(h => h.Tur == tur);

    public override string ToString() => $"Kasa {AcilisGunu:dd.MM.yyyy} ({(AcikMi ? "açık" : "kapalı")}, kasada {Para.Metin(KasadakiNakit)})";
}
