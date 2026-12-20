namespace Liganta.Core.Sms;

public class SmsMesaji
{
    public const int HataNedeniEnFazlaUzunluk = 300;

    public Guid Id { get; private set; }

    public Guid HastaId { get; private set; }

    public string Telefon { get; private set; } = string.Empty;

    public SmsSablonTuru Sablon { get; private set; }

    public string Metin { get; private set; } = string.Empty;

    public SmsDurumu Durum { get; private set; }

    public DateTime OlusturmaZamani { get; private set; }

    public DateTime? GonderimZamani { get; private set; }

    public string? HataNedeni { get; private set; }

    public Guid? GonderenKullaniciId { get; private set; }

    protected SmsMesaji()
    {
    }

    public SmsMesaji(Guid hastaId, string telefon, SmsSablonTuru sablon, string metin, DateTime olusturmaZamani, Guid? gonderenKullaniciId)
    {
        if (string.IsNullOrWhiteSpace(telefon))
        {
            throw new SmsHatasi("Mesaj için telefon numarası gerekli.");
        }
        SmsSablonlari.IcerigiDenetle(metin);
        Id = Guid.NewGuid();
        HastaId = hastaId;
        Telefon = telefon;
        Sablon = sablon;
        Metin = metin;
        OlusturmaZamani = olusturmaZamani;
        GonderenKullaniciId = gonderenKullaniciId;
        Durum = SmsDurumu.Bekliyor;
    }

    public void GonderildiIsaretle(DateTime zaman)
    {
        Durum = SmsDurumu.Gonderildi;
        GonderimZamani = zaman;
        HataNedeni = null;
    }

    public void HataIsaretle(string nedeni)
    {
        Durum = SmsDurumu.Hata;
        HataNedeni = nedeni.Length > HataNedeniEnFazlaUzunluk ? nedeni[..HataNedeniEnFazlaUzunluk] : nedeni;
    }
}
