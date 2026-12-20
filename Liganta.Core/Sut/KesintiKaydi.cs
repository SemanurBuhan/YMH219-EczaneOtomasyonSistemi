namespace Liganta.Core.Sut;

public class KesintiKaydi
{
    public const int GerekceEnAzUzunluk = 5;
    public const int GerekceEnFazlaUzunluk = 500;

    private string _sgkGerekcesi = string.Empty;
    private decimal _tutar;

    public Guid Id { get; private set; }

    public Guid? ReceteId { get; private set; }

    public DateOnly Tarih { get; private set; }

    public decimal Tutar
    {
        get => _tutar;
        private set
        {
            if (value <= 0 || value != decimal.Round(value, 2))
            {
                throw new SutHatasi("Kesinti tutarı sıfırdan büyük olmalı ve en fazla iki kuruş hanesi içermeli.");
            }
            _tutar = value;
        }
    }

    public string SgkGerekcesi
    {
        get => _sgkGerekcesi;
        private set
        {
            var temiz = string.Join(' ', (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (temiz.Length < GerekceEnAzUzunluk)
            {
                throw new SutHatasi("SGK'nın kesinti gerekçesini yazın; tekrarlayan gerekçeler kural önerisi çıkarır.");
            }
            if (temiz.Length > GerekceEnFazlaUzunluk)
            {
                throw new SutHatasi($"Gerekçe en fazla {GerekceEnFazlaUzunluk} karakter olabilir.");
            }
            _sgkGerekcesi = temiz;
        }
    }

    public Guid? IlgiliSutKuraliId { get; private set; }

    public KesintiItirazDurumu ItirazDurumu { get; private set; }

    public DateTime KayitZamani { get; private set; }

    public Guid KaydedenKullaniciId { get; private set; }

    protected KesintiKaydi()
    {
    }

    public KesintiKaydi(Guid? receteId, DateOnly tarih, decimal tutar, string sgkGerekcesi, Guid? ilgiliSutKuraliId, DateTime kayitZamani, Guid kaydedenKullaniciId)
    {
        if (kaydedenKullaniciId == Guid.Empty)
        {
            throw new SutHatasi("Kesinti kaydını giren kullanıcı belli olmalı.");
        }
        if (receteId == Guid.Empty || ilgiliSutKuraliId == Guid.Empty)
        {
            throw new SutHatasi("Reçete ya da kural kimliği boş olamaz; yoksa boş bırakın.");
        }
        Id = Guid.NewGuid();
        ReceteId = receteId;
        Tarih = tarih;
        Tutar = tutar;
        SgkGerekcesi = sgkGerekcesi;
        IlgiliSutKuraliId = ilgiliSutKuraliId;
        KayitZamani = kayitZamani;
        KaydedenKullaniciId = kaydedenKullaniciId;
        ItirazDurumu = KesintiItirazDurumu.Yok;
    }

    public void ItirazDurumunuGuncelle(KesintiItirazDurumu yeni)
    {
        if (!Enum.IsDefined(yeni))
        {
            throw new SutHatasi("İtiraz durumu tanımlı değerlerden biri olmalı.");
        }
        if (ItirazDurumu is KesintiItirazDurumu.Kabul or KesintiItirazDurumu.Red && yeni != ItirazDurumu)
        {
            throw new SutHatasi("Sonuçlanmış bir itiraz değiştirilemez.");
        }
        ItirazDurumu = yeni;
    }
}
