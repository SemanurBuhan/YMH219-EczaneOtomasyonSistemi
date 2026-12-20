namespace Liganta.Core.Sms;

public sealed record SmsGonderilenSatiri(Guid Id, Guid HastaId, string HastaAdi, SmsSablonTuru Sablon, string Metin, SmsDurumu Durum, DateTime Zaman, string? HataNedeni)
{
    public string SablonAdi => Sablon switch
    {
        SmsSablonTuru.RaporBitiyor => "Rapor bitiyor",
        SmsSablonTuru.IlacBitiyor => "İlaç bitiyor",
        _ => "Emanet hazır"
    };

    public string DurumAdi => Durum switch
    {
        SmsDurumu.Gonderildi => "Gönderildi",
        SmsDurumu.Hata => "Hata",
        _ => "Bekliyor"
    };
}
