namespace Liganta.Core.Arayuzler;

public sealed record StokGirisSonucu(
    Guid UrunId,
    string UrunAdi,
    Guid StokPartisiId,
    Guid KarekodKutuId,
    string PartiNo,
    DateOnly SonKullanmaTarihi,
    bool YeniPartiOlusturuldu,
    int PartidekiMiktar);
