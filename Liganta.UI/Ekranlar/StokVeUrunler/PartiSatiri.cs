using Liganta.Core.Stok;

namespace Liganta.UI.Ekranlar.StokVeUrunler;

public enum MiatDurumu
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
    MiatDurumu Durum)
{
    public const int YaklasanGunSayisi = 30;

    public string DurumMetni => Durum switch
    {
        MiatDurumu.Gecti => "Miadı geçti",
        MiatDurumu.Yaklasiyor => $"{KalanGun} gün kaldı",
        _ => "Uygun"
    };

    public static PartiSatiri Olustur(StokPartisi parti, DateOnly bugun)
    {
        ArgumentNullException.ThrowIfNull(parti);
        var kalan = parti.MiadinaKalanGun(bugun);
        var durum = kalan < 0 ? MiatDurumu.Gecti : kalan <= YaklasanGunSayisi ? MiatDurumu.Yaklasiyor : MiatDurumu.Uygun;
        return new PartiSatiri(
            parti.PartiNo,
            parti.SonKullanmaTarihi.ToDateTime(TimeOnly.MinValue),
            parti.Miktar,
            parti.AlisFiyati,
            kalan,
            durum);
    }
}
