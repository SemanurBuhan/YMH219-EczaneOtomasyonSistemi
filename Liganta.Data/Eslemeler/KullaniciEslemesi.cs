using Liganta.Core.Kimlik;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class KullaniciEslemesi : IEntityTypeConfiguration<Kullanici>
{
    public const string KullaniciAdiKuraliAdi = "ck_kullanicilar_kullanici_adi_kucuk_harf";

    public const string KullaniciAdiKurali = "kullanici_adi ~ '^[a-z0-9]+(\\.[a-z0-9]+)*$'";

    public void Configure(EntityTypeBuilder<Kullanici> kullanici)
    {
        kullanici.ToTable("kullanicilar", EslemeSabitleri.KimlikSemasi);

        kullanici.HasKey(k => k.Id);
        kullanici.Property(k => k.Id).ValueGeneratedNever();

        kullanici.Property(k => k.KullaniciAdi)
            .HasMaxLength(Kullanici.KullaniciAdiEnFazlaUzunluk)
            .IsRequired();
        kullanici.HasIndex(k => k.KullaniciAdi).IsUnique();

        kullanici.Property(k => k.AdSoyad)
            .HasMaxLength(Kullanici.AdSoyadEnFazlaUzunluk)
            .IsRequired();

        kullanici.Property(k => k.Rol)
            .HasConversion<int>()
            .IsRequired();

        kullanici.Property(k => k.ParolaOzeti)
            .HasMaxLength(Kullanici.ParolaOzetiEnFazlaUzunluk)
            .IsRequired();

        kullanici.Property(k => k.Aktif).IsRequired();
        kullanici.Property(k => k.OlusturmaTarihi).IsRequired();
        kullanici.Property(k => k.SonGirisTarihi);
        kullanici.Property(k => k.HataliGirisSayisi).IsRequired();
        kullanici.Property(k => k.KilitBitisZamani);

        kullanici.Ignore(k => k.RolAdi);
    }
}
