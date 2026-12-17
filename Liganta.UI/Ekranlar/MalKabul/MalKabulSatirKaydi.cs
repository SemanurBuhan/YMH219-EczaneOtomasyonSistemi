using Liganta.Core.MalKabul;

namespace Liganta.UI.Ekranlar.MalKabul;

public sealed record MalKabulSatirKaydi(
    int SiraNo,
    MalKabulSatiriDurumu Durum,
    string DurumAdi,
    string Urun,
    string Gtin,
    string SeriNo,
    string PartiNo,
    DateOnly? SonKullanmaTarihi,
    decimal AlisFiyati,
    string Aciklama)
{
    public static MalKabulSatirKaydi Olustur(MalKabulSatiri satir)
    {
        ArgumentNullException.ThrowIfNull(satir);
        var urun = satir.Durum switch
        {
            MalKabulSatiriDurumu.KabulEdildi => satir.UrunAdi ?? "Ürün",
            MalKabulSatiriDurumu.Bekliyor => "Okundu, stoğa işleniyor...",
            _ => satir.UrunAdi ?? "Tanınmadı"
        };
        var aciklama = satir.Durum switch
        {
            MalKabulSatiriDurumu.KabulEdildi => "Stoğa eklendi.",
            MalKabulSatiriDurumu.Bekliyor => string.Empty,
            _ => satir.HataMesaji ?? string.Empty
        };
        return new MalKabulSatirKaydi(
            satir.SiraNo,
            satir.Durum,
            satir.DurumAdi,
            urun,
            satir.Gtin ?? string.Empty,
            satir.SeriNo ?? string.Empty,
            satir.PartiNo ?? string.Empty,
            satir.SonKullanmaTarihi,
            satir.AlisFiyati,
            aciklama);
    }
}
