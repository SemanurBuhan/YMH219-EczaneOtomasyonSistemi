namespace Liganta.Core.Arayuzler;

public sealed record MiadiYaklasanParti(
    Guid StokPartisiId,
    Guid UrunId,
    string UrunAdi,
    string PartiNo,
    DateOnly SonKullanmaTarihi,
    int Miktar,
    int KalanGun);
