using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;

namespace Liganta.Core.MalKabul;

public sealed class MalKabulSatiri
{
    public int SiraNo { get; }

    public string HamKarekod { get; }

    public decimal AlisFiyati { get; }

    public DateTime OkutmaZamani { get; }

    public MalKabulSatiriDurumu Durum { get; }

    public string? Gtin { get; }

    public string? SeriNo { get; }

    public string? PartiNo { get; }

    public DateOnly? SonKullanmaTarihi { get; }

    public Guid? UrunId { get; }

    public string? UrunAdi { get; }

    public string? HataMesaji { get; }

    public DateTime? IslenmeZamani { get; }

    public bool BekliyorMu => Durum == MalKabulSatiriDurumu.Bekliyor;

    public bool KabulEdildiMi => Durum == MalKabulSatiriDurumu.KabulEdildi;

    public bool HataliMi => Durum == MalKabulSatiriDurumu.Hata;

    public string DurumAdi => DurumAdiGetir(Durum);

    internal string? KutuAnahtari => Gtin is null || SeriNo is null ? null : $"{Gtin}|{SeriNo}";

    private MalKabulSatiri(
        int siraNo,
        string hamKarekod,
        decimal alisFiyati,
        DateTime okutmaZamani,
        MalKabulSatiriDurumu durum,
        string? gtin,
        string? seriNo,
        string? partiNo,
        DateOnly? sonKullanmaTarihi,
        Guid? urunId,
        string? urunAdi,
        string? hataMesaji,
        DateTime? islenmeZamani)
    {
        SiraNo = siraNo;
        HamKarekod = hamKarekod;
        AlisFiyati = alisFiyati;
        OkutmaZamani = okutmaZamani;
        Durum = durum;
        Gtin = gtin;
        SeriNo = seriNo;
        PartiNo = partiNo;
        SonKullanmaTarihi = sonKullanmaTarihi;
        UrunId = urunId;
        UrunAdi = urunAdi;
        HataMesaji = hataMesaji;
        IslenmeZamani = islenmeZamani;
    }

    public static string DurumAdiGetir(MalKabulSatiriDurumu durum) => durum switch
    {
        MalKabulSatiriDurumu.Bekliyor => "Bekliyor",
        MalKabulSatiriDurumu.KabulEdildi => "Kabul edildi",
        MalKabulSatiriDurumu.Hata => "Hata",
        _ => durum.ToString()
    };

    internal static MalKabulSatiri Bekleyen(int siraNo, string hamKarekod, decimal alisFiyati, DateTime okutmaZamani, KarekodBilgisi? bilgi)
    {
        if (siraNo <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(siraNo), siraNo, "Sıra numarası sıfırdan büyük olmalıdır.");
        }
        ArgumentNullException.ThrowIfNull(hamKarekod);
        if (alisFiyati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(alisFiyati), alisFiyati, "Alış fiyatı negatif olamaz.");
        }

        return new MalKabulSatiri(
            siraNo,
            hamKarekod,
            alisFiyati,
            okutmaZamani,
            MalKabulSatiriDurumu.Bekliyor,
            bilgi?.Gtin.Gtin14,
            bilgi?.SeriNo,
            bilgi?.PartiNo,
            bilgi?.SonKullanmaTarihi,
            null,
            null,
            null,
            null);
    }

    internal MalKabulSatiri KabulEt(StokGirisSonucu sonuc, DateTime islenmeZamani)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        BekliyorOlmali();
        return new MalKabulSatiri(
            SiraNo,
            HamKarekod,
            AlisFiyati,
            OkutmaZamani,
            MalKabulSatiriDurumu.KabulEdildi,
            Gtin,
            SeriNo,
            sonuc.PartiNo,
            sonuc.SonKullanmaTarihi,
            sonuc.UrunId,
            sonuc.UrunAdi,
            null,
            islenmeZamani);
    }

    internal MalKabulSatiri HataVer(string hataMesaji, DateTime islenmeZamani)
    {
        if (string.IsNullOrWhiteSpace(hataMesaji))
        {
            throw new ArgumentException("Hata mesajı boş olamaz.", nameof(hataMesaji));
        }
        BekliyorOlmali();
        return new MalKabulSatiri(
            SiraNo,
            HamKarekod,
            AlisFiyati,
            OkutmaZamani,
            MalKabulSatiriDurumu.Hata,
            Gtin,
            SeriNo,
            PartiNo,
            SonKullanmaTarihi,
            null,
            null,
            hataMesaji.Trim(),
            islenmeZamani);
    }

    public override string ToString()
    {
        var urun = UrunAdi ?? Gtin ?? HamKarekod;
        return HataMesaji is null ? $"{SiraNo}. {urun} - {DurumAdi}" : $"{SiraNo}. {urun} - {DurumAdi}: {HataMesaji}";
    }

    private void BekliyorOlmali()
    {
        if (Durum != MalKabulSatiriDurumu.Bekliyor)
        {
            throw new InvalidOperationException($"{SiraNo}. satır {DurumAdi} durumunda; yalnızca bekleyen satır sonuçlandırılabilir.");
        }
    }
}
