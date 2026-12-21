using Liganta.Core.GidenKutusu;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class GidenMesajEslemesi : IEntityTypeConfiguration<GidenMesaj>
{
    public const string BekleyenKosulu = "durum = 'Bekliyor'";

    public void Configure(EntityTypeBuilder<GidenMesaj> mesaj)
    {
        mesaj.ToTable("giden_mesajlar", EslemeSabitleri.MesajSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_giden_mesajlar_deneme_sayisi_negatif_degil", "deneme_sayisi >= 0");
            tablo.HasCheckConstraint("ck_giden_mesajlar_sonuclanan_zamanli", "durum = 'Bekliyor' OR gonderim_zamani IS NOT NULL");
        });

        mesaj.HasKey(m => m.Id);
        mesaj.Property(m => m.Id).ValueGeneratedNever();

        mesaj.Property(m => m.Tur)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        mesaj.Property(m => m.IlgiliKayitId).IsRequired();
        mesaj.Property(m => m.Icerik).HasColumnType("jsonb").IsRequired();

        mesaj.Property(m => m.Durum)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        mesaj.Property(m => m.OlusturmaZamani).IsRequired();
        mesaj.Property(m => m.DenemeSayisi).IsRequired();
        mesaj.Property(m => m.SonDenemeZamani);
        mesaj.Property(m => m.SiradakiDenemeZamani).IsRequired();
        mesaj.Property(m => m.SonHata).HasMaxLength(GidenMesaj.HataEnFazlaUzunluk);
        mesaj.Property(m => m.GonderimZamani);
        mesaj.Property(m => m.Sonuc).HasMaxLength(GidenMesaj.SonucEnFazlaUzunluk);

        mesaj.Ignore(m => m.BekliyorMu);

        mesaj.HasIndex(m => new { m.OlusturmaZamani, m.Id })
            .HasDatabaseName("ix_giden_mesajlar_bekleyen_sirasi")
            .HasFilter(BekleyenKosulu);
        mesaj.HasIndex(m => m.IlgiliKayitId);
    }
}
