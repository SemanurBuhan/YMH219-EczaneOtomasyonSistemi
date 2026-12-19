using Liganta.Core.Cariler;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class KasaHareketiEslemesi : IEntityTypeConfiguration<KasaHareketi>
{
    public const string SatisinTekYazimiIndeksi = "ux_kasa_hareketleri_satis_id_tur";

    private const string SatisTurleri = "'NakitSatis', 'KartSatis'";

    private const string TahsilatTurleri = "'NakitTahsilat', 'KartTahsilat'";

    public void Configure(EntityTypeBuilder<KasaHareketi> hareket)
    {
        hareket.ToTable("kasa_hareketleri", EslemeSabitleri.SatisSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_kasa_hareketleri_tutar_pozitif", "tutar > 0");
            tablo.HasCheckConstraint("ck_kasa_hareketleri_satis_bagi", $"(tur IN ({SatisTurleri})) = (satis_id IS NOT NULL)");
            tablo.HasCheckConstraint("ck_kasa_hareketleri_cari_yalniz_tahsilatta", $"cari_hesap_id IS NULL OR tur IN ({TahsilatTurleri})");
        });

        hareket.HasKey(h => h.Id);
        hareket.Property(h => h.Id).ValueGeneratedNever();

        hareket.Property(h => h.KasaOturumuId).IsRequired();

        hareket.Property(h => h.Tur)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        hareket.Property(h => h.Tutar)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        hareket.Property(h => h.Tarih).IsRequired();
        hareket.Property(h => h.KullaniciId).IsRequired();

        hareket.Property(h => h.Aciklama)
            .HasMaxLength(KasaHareketi.AciklamaEnFazlaUzunluk);

        hareket.Property(h => h.SatisId);
        hareket.Property(h => h.CariHesapId);

        hareket.Ignore(h => h.Yon);
        hareket.Ignore(h => h.GirisMi);
        hareket.Ignore(h => h.NakitMi);
        hareket.Ignore(h => h.IsaretliTutar);
        hareket.Ignore(h => h.TurAdi);

        hareket.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(h => h.KullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasOne<Satis>()
            .WithMany()
            .HasForeignKey(h => h.SatisId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasOne<CariHesap>()
            .WithMany()
            .HasForeignKey(h => h.CariHesapId)
            .OnDelete(DeleteBehavior.Restrict);

        hareket.HasIndex(h => new { h.KasaOturumuId, h.Tarih });
        hareket.HasIndex(h => h.KullaniciId);
        hareket.HasIndex(h => h.CariHesapId);
        hareket.HasIndex(h => new { h.SatisId, h.Tur }, SatisinTekYazimiIndeksi)
            .HasDatabaseName(SatisinTekYazimiIndeksi)
            .IsUnique()
            .HasFilter("satis_id IS NOT NULL");
    }
}
