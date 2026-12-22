namespace Liganta.Core.Sut.Takip;

public class SutDuyurusu
{
    public const int KaynakNoEnFazlaUzunluk = 60;
    public const int BaslikEnFazlaUzunluk = 160;
    public const int OzetEnFazlaUzunluk = 600;
    public const int AsilMetinEnFazlaUzunluk = 4000;
    public const int RetNedeniEnAzUzunluk = 3;
    public const int RetNedeniEnFazlaUzunluk = 300;

    private string _kaynakNo = string.Empty;
    private string _baslik = string.Empty;
    private string _neDegisti = string.Empty;
    private string _kimiEtkiler = string.Empty;
    private string _asilMetin = string.Empty;

    public Guid Id { get; private set; }

    public string KaynakNo
    {
        get => _kaynakNo;
        private set => _kaynakNo = Gerekli(value, "Duyuru numarası", KaynakNoEnFazlaUzunluk);
    }

    public SutDuyuruTuru Tur { get; private set; }

    public DateOnly YayinTarihi { get; private set; }

    public string Baslik
    {
        get => _baslik;
        private set => _baslik = Gerekli(value, "Duyuru başlığı", BaslikEnFazlaUzunluk);
    }

    public string NeDegisti
    {
        get => _neDegisti;
        private set => _neDegisti = Gerekli(value, "Ne değişti", OzetEnFazlaUzunluk);
    }

    public string KimiEtkiler
    {
        get => _kimiEtkiler;
        private set => _kimiEtkiler = Gerekli(value, "Kimi etkiler", OzetEnFazlaUzunluk);
    }

    public DateOnly YururlukTarihi { get; private set; }

    public string AsilMetin
    {
        get => _asilMetin;
        private set => _asilMetin = Gerekli(value, "Asıl metin", AsilMetinEnFazlaUzunluk);
    }

    public Guid KuralId { get; private set; }

    public Guid? OncekiKuralId { get; private set; }

    public SutDuyuruDurumu Durum { get; private set; }

    public DateTime AlinmaZamani { get; private set; }

    public DateTime? KararZamani { get; private set; }

    public Guid? KararVerenKullaniciId { get; private set; }

    public string? RetNedeni { get; private set; }

    protected SutDuyurusu()
    {
    }

    public SutDuyurusu(SutDuyuruTaslagi taslak, Guid kuralId, Guid? oncekiKuralId, DateTime alinmaZamani)
    {
        ArgumentNullException.ThrowIfNull(taslak);
        if (kuralId == Guid.Empty || oncekiKuralId == Guid.Empty)
        {
            throw new SutHatasi("Duyurunun kural taslağı belli olmalı.");
        }
        if (!Enum.IsDefined(taslak.Tur))
        {
            throw new SutHatasi("Duyurunun kaynağı tanımlı değerlerden biri olmalı.");
        }
        if (taslak.YururlukTarihi < taslak.YayinTarihi)
        {
            throw new SutHatasi("Yürürlük tarihi yayın tarihinden önce olamaz.");
        }
        Id = Guid.NewGuid();
        KaynakNo = taslak.KaynakNo;
        Tur = taslak.Tur;
        YayinTarihi = taslak.YayinTarihi;
        Baslik = taslak.Baslik;
        NeDegisti = taslak.NeDegisti;
        KimiEtkiler = taslak.KimiEtkiler;
        YururlukTarihi = taslak.YururlukTarihi;
        AsilMetin = taslak.AsilMetin;
        KuralId = kuralId;
        OncekiKuralId = oncekiKuralId;
        AlinmaZamani = alinmaZamani;
        Durum = SutDuyuruDurumu.Bekliyor;
    }

    public string KaynakAdi => Tur.Ad();

    public void Onayla(DateTime zaman, Guid kullaniciId)
    {
        KararVer(zaman, kullaniciId);
        Durum = SutDuyuruDurumu.Onaylandi;
    }

    public void Reddet(DateTime zaman, Guid kullaniciId, string? neden)
    {
        var temiz = string.Join(' ', (neden ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (temiz.Length < RetNedeniEnAzUzunluk)
        {
            throw new SutHatasi("Reddetme nedenini yazın; değişiklik kurala girmeyecek ve neden kayıtta kalacak.");
        }
        if (temiz.Length > RetNedeniEnFazlaUzunluk)
        {
            throw new SutHatasi($"Reddetme nedeni en fazla {RetNedeniEnFazlaUzunluk} karakter olabilir.");
        }
        KararVer(zaman, kullaniciId);
        RetNedeni = temiz;
        Durum = SutDuyuruDurumu.Reddedildi;
    }

    private void KararVer(DateTime zaman, Guid kullaniciId)
    {
        if (kullaniciId == Guid.Empty)
        {
            throw new SutHatasi("Kararı veren kullanıcı belli olmalı.");
        }
        if (Durum != SutDuyuruDurumu.Bekliyor)
        {
            throw new SutHatasi("Bu değişiklik için karar zaten verilmiş.");
        }
        KararZamani = zaman;
        KararVerenKullaniciId = kullaniciId;
    }

    private static string Gerekli(string? deger, string alan, int enFazla)
    {
        var temiz = (deger ?? string.Empty).Trim();
        if (temiz.Length == 0)
        {
            throw new SutHatasi($"{alan} boş olamaz.");
        }
        if (temiz.Length > enFazla)
        {
            throw new SutHatasi($"{alan} en fazla {enFazla} karakter olabilir.");
        }
        return temiz;
    }
}
