namespace Liganta.Core.Its;

public enum ItsKutuDurumu
{
    Eczanede = 0,
    Satildi = 1,
    Deaktif = 2
}

public enum ItsBildirimTuru
{
    Alim = 0,
    Satis = 1,
    Deaktivasyon = 2
}

public sealed record ItsKutuKaydi(string Gtin, string SeriNo, string PartiNo, DateOnly SonKullanmaTarihi, ItsKutuDurumu Durum);

public sealed record ItsBildirimIstegi(ItsBildirimTuru Tur, string Gtin, string SeriNo, string PartiNo, DateOnly SonKullanmaTarihi);

public sealed record ItsBildirimYaniti(bool KabulEdildi, string Mesaj);
