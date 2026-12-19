using Liganta.Core.Urunler;

namespace Liganta.Core.Stok;

public class KarekodKutu
{
    public const int SeriNoEnFazlaUzunluk = 20;

    public const int PartiNoEnFazlaUzunluk = 20;

    public Guid Id { get; private set; }

    public Barkod Gtin { get; private set; }

    public string SeriNo { get; private set; }

    public string PartiNo { get; private set; }

    public DateOnly SonKullanmaTarihi { get; private set; }

    public Guid StokPartisiId { get; private set; }

    public KarekodKutuDurumu Durum { get; private set; }

    public DateTime? SonDurumTarihi { get; private set; }

    protected KarekodKutu()
    {
        Gtin = null!;
        SeriNo = null!;
        PartiNo = null!;
    }

    public KarekodKutu(Barkod gtin, string seriNo, string partiNo, DateOnly sonKullanmaTarihi, Guid stokPartisiId)
    {
        ArgumentNullException.ThrowIfNull(gtin);
        if (stokPartisiId == Guid.Empty)
        {
            throw new ArgumentException("Karekodlu kutu bir stok partisine bağlı olmalıdır.", nameof(stokPartisiId));
        }

        Id = Guid.NewGuid();
        Gtin = gtin;
        SeriNo = MetinDogrula(seriNo, SeriNoEnFazlaUzunluk, "Seri numarası", nameof(seriNo));
        PartiNo = MetinDogrula(partiNo, PartiNoEnFazlaUzunluk, "Parti numarası", nameof(partiNo));
        SonKullanmaTarihi = sonKullanmaTarihi;
        StokPartisiId = stokPartisiId;
        Durum = KarekodKutuDurumu.Stokta;
    }

    public bool StoktaMi => Durum == KarekodKutuDurumu.Stokta;

    public bool MiadiDolmusMu(DateOnly bugun) => SonKullanmaTarihi < bugun;

    public bool AyrildiMi => Durum == KarekodKutuDurumu.Ayrildi;

    public void Ayir(DateTime tarih) => DurumDegistir(KarekodKutuDurumu.Stokta, KarekodKutuDurumu.Ayrildi, "satış için ayrılamaz", tarih);

    public void AyirmayiBirak(DateTime tarih) => DurumDegistir(KarekodKutuDurumu.Ayrildi, KarekodKutuDurumu.Stokta, "stoğa geri bırakılamaz", tarih);

    public void SatisaCik(DateTime tarih)
    {
        if (Durum == KarekodKutuDurumu.Stokta)
        {
            Ayir(tarih);
        }
        DurumDegistir(KarekodKutuDurumu.Ayrildi, KarekodKutuDurumu.Satildi, "satılamaz", tarih);
    }

    public void IadeAl(DateTime tarih) => DurumDegistir(KarekodKutuDurumu.Satildi, KarekodKutuDurumu.Stokta, "müşteriden iade alınamaz", tarih);

    public void DepoyaIadeEt(DateTime tarih) => DurumDegistir(KarekodKutuDurumu.Stokta, KarekodKutuDurumu.IadeEdildi, "depoya iade edilemez", tarih);

    public void ImhaEt(DateTime tarih) => DurumDegistir(KarekodKutuDurumu.Stokta, KarekodKutuDurumu.ImhaEdildi, "imha edilemez", tarih);

    public override string ToString() => $"{Gtin.Gtin14} / {SeriNo}";

    private void DurumDegistir(KarekodKutuDurumu beklenen, KarekodKutuDurumu yeni, string islem, DateTime tarih)
    {
        if (Durum != beklenen)
        {
            throw new InvalidOperationException($"{SeriNo} seri numaralı kutu {Durum} durumunda olduğu için {islem}.");
        }
        Durum = yeni;
        SonDurumTarihi = tarih;
    }

    private static string MetinDogrula(string deger, int enFazlaUzunluk, string alanAdi, string parametreAdi)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            throw new ArgumentException($"{alanAdi} boş olamaz.", parametreAdi);
        }
        var temiz = deger.Trim();
        if (temiz.Length > enFazlaUzunluk)
        {
            throw new ArgumentException($"{alanAdi} en fazla {enFazlaUzunluk} karakter olabilir.", parametreAdi);
        }
        return temiz;
    }
}
