namespace Liganta.Core.Its;

public sealed record DeaktivasyonAdayi(Guid KutuId, Guid UrunId, string UrunAdi, string SeriNo, string PartiNo, DateOnly SonKullanmaTarihi, IReadOnlyList<DeaktivasyonNedeni> Nedenler);

public sealed record DeaktivasyonSatiri(Guid Id, string UrunAdi, string SeriNo, string PartiNo, DateOnly SonKullanmaTarihi, DeaktivasyonNedeni Neden, string? Aciklama, DateTime Zaman, string KullaniciAdi, ItsBildirimDurumu? BildirimDurumu);

public sealed record BozukKarekodSatiri(Guid Id, string UrunAdi, BozukKarekodSorunu Sorun, string? DepoAdi, string? Not, BozukKarekodDurumu Durum, DateTime KayitZamani, DateTime? SonDurumZamani, string KullaniciAdi);

public sealed record BozukKarekodGirdisi(Guid UrunId, BozukKarekodSorunu Sorun, string? DepoAdi, string? Not);
