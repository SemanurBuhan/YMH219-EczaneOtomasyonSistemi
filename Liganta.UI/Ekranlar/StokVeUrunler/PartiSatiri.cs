using Liganta.Core.Stok;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public enum MiadDurumu
{
    Uygun,
    Yaklasiyor,
    Gecti
}

public sealed record PartiSatiri(
    string PartiNo,
    DateTime SonKullanmaTarihi,
    int Miktar,
    decimal AlisFiyati,
    int KalanGun,
    MiadDurumu Durum)
{
    public const int YaklasanGunSayisi = 60;

    public string DurumMetni => Durum switch
    {
        MiadDurumu.Gecti => "Miadı geçti",
        MiadDurumu.Yaklasiyor => $"{KalanGun} gün kaldı",
        _ => "Uygun"
    };

    public static PartiSatiri Olustur(StokPartisi parti, DateOnly bugun)
    {
        ArgumentNullException.ThrowIfNull(parti);
        var kalan = parti.MiadinaKalanGun(bugun);
        var durum = kalan < 0 ? MiadDurumu.Gecti : kalan <= YaklasanGunSayisi ? MiadDurumu.Yaklasiyor : MiadDurumu.Uygun;
        return new PartiSatiri(
            parti.PartiNo,
            parti.SonKullanmaTarihi.ToDateTime(TimeOnly.MinValue),
            parti.Miktar,
            parti.AlisFiyati,
            kalan,
            durum);
    }
}
