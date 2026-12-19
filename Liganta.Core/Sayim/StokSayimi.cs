using Liganta.Core.Stok;
using Liganta.Core.Zaman;

namespace Liganta.Core.Sayim;

public sealed class StokSayimi
{
    public const int SayanKullaniciAdiEnFazlaUzunluk = 100;

    private readonly List<SayimSatiri> _satirlar = [];

    private readonly TimeProvider _saat;

    public Guid Id { get; }

    public DateTime BaslamaZamani { get; }

    public string? SayanKullaniciAdi { get; }

    public bool Uygulandi { get; private set; }

    public DateTime? UygulanmaZamani { get; private set; }

    public IReadOnlyList<SayimSatiri> Satirlar => _satirlar.AsReadOnly();

    public int SayilanSatirSayisi => _satirlar.Count(s => s.SayildiMi);

    public int SayilmayanSatirSayisi => _satirlar.Count(s => !s.SayildiMi);

    public int FarkliSatirSayisi => _satirlar.Count(s => s.FarkVarMi);

    public int ToplamFazla => _satirlar.Where(s => s.Fark > 0).Sum(s => s.Fark);

    public int ToplamEksik => _satirlar.Where(s => s.Fark < 0).Sum(s => -s.Fark);

    public decimal TutarFarki => _satirlar.Sum(s => s.TutarFarki);

    public StokSayimi(DateTime baslamaZamani, string? sayanKullaniciAdi = null, TimeProvider? saat = null)
    {
        string? temizAd = null;
        if (!string.IsNullOrWhiteSpace(sayanKullaniciAdi))
        {
            temizAd = sayanKullaniciAdi.Trim();
            if (temizAd.Length > SayanKullaniciAdiEnFazlaUzunluk)
            {
                throw new ArgumentException($"Sayan kullanıcı adı en fazla {SayanKullaniciAdiEnFazlaUzunluk} karakter olabilir.", nameof(sayanKullaniciAdi));
            }
        }

        _saat = saat ?? TimeProvider.System;
        Id = Guid.NewGuid();
        BaslamaZamani = baslamaZamani;
        SayanKullaniciAdi = temizAd;
    }

    public SayimSatiri SatirEkle(string urunAdi, string? barkod, StokPartisi parti)
    {
        ArgumentNullException.ThrowIfNull(parti);
        if (Uygulandi)
        {
            throw new InvalidOperationException("Uygulanmış sayıma satır eklenemez.");
        }
        if (_satirlar.Any(s => s.StokPartisiId == parti.Id))
        {
            throw new InvalidOperationException($"{parti.PartiNo} partisi bu sayımda zaten var.");
        }

        var satir = new SayimSatiri(this, urunAdi, barkod, parti);
        _satirlar.Add(satir);
        return satir;
    }

    public SayimSatiri? SatirBul(Guid stokPartisiId) => _satirlar.FirstOrDefault(s => s.StokPartisiId == stokPartisiId);

    public void Say(Guid stokPartisiId, int sayilanMiktar)
    {
        var satir = SatirBul(stokPartisiId)
            ?? throw new InvalidOperationException("Bu parti sayım listesinde yok.");
        satir.Say(sayilanMiktar);
    }

    internal DateTime SimdiUtc() => TurkiyeSaati.SimdiUtc(_saat);

    internal void UygulandiOlarakIsaretle(DateTime zaman)
    {
        if (Uygulandi)
        {
            throw new InvalidOperationException("Bu sayım zaten uygulandı.");
        }
        Uygulandi = true;
        UygulanmaZamani = zaman;
    }
}
