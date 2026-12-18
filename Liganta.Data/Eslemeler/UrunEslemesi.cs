using Liganta.Core.Urunler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class UrunEslemesi : IEntityTypeConfiguration<Urun>
{
    public const string TurKolonu = "tur";

    public const string IlacTuru = "ilac";

    public const string IlacDisiTuru = "ilac_disi";

    public void Configure(EntityTypeBuilder<Urun> urun)
    {
        urun.ToTable("urunler", EslemeSabitleri.KatalogSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_urunler_satis_fiyati_negatif_degil", "satis_fiyati >= 0");
            tablo.HasCheckConstraint("ck_urunler_kritik_stok_seviyesi_negatif_degil", "kritik_stok_seviyesi >= 0");
        });

        urun.HasKey(u => u.Id);
        urun.Property(u => u.Id).ValueGeneratedNever();

        urun.HasDiscriminator<string>(TurKolonu)
            .HasValue<Ilac>(IlacTuru)
            .HasValue<IlacDisiUrun>(IlacDisiTuru);
        urun.Property<string>(TurKolonu).HasMaxLength(20).IsRequired();

        urun.Property(u => u.Ad)
            .HasMaxLength(Urun.AdEnFazlaUzunluk)
            .IsRequired();

        urun.Property(u => u.Barkod)
            .HasConversion(new BarkodDonusturucu())
            .HasMaxLength(EslemeSabitleri.BarkodUzunlugu)
            .IsRequired();
        urun.HasIndex(u => u.Barkod).IsUnique();

        urun.Property(u => u.SatisFiyati)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik);

        urun.Property(u => u.KdvOrani);
        urun.Property(u => u.KritikStokSeviyesi);
        urun.Property(u => u.Aktif);

        urun.HasIndex(u => u.Ad);

        urun.Ignore(u => u.KarekodTakibiGerekir);
        urun.Ignore(u => u.ReceteGerekir);
        urun.Ignore(u => u.TurAdi);
    }
}
