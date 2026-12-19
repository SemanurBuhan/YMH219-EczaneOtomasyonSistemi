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
