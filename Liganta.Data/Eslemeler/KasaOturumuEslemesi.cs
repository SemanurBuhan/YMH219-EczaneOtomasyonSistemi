using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class KasaOturumuEslemesi : IEntityTypeConfiguration<KasaOturumu>
{
    public const string TekAcikKasaIndeksi = "ux_kasa_oturumlari_tek_acik_kasa";

    public void Configure(EntityTypeBuilder<KasaOturumu> oturum)
    {
        oturum.ToTable("kasa_oturumlari", EslemeSabitleri.SatisSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_kasa_oturumlari_acilis_nakdi_negatif_degil", "acilis_nakdi >= 0");
            tablo.HasCheckConstraint("ck_kasa_oturumlari_sayilan_nakit_negatif_degil", "sayilan_nakit >= 0");
            tablo.HasCheckConstraint("ck_kasa_oturumlari_pos_toplami_negatif_degil", "pos_toplami >= 0");
            tablo.HasCheckConstraint("ck_kasa_oturumlari_kapanis_butun",
                "(kapanis_zamani IS NULL) = (kapatan_kullanici_id IS NULL) AND (kapanis_zamani IS NULL) = (sayilan_nakit IS NULL)");
            tablo.HasCheckConstraint("ck_kasa_oturumlari_kapanis_acilistan_sonra", "kapanis_zamani IS NULL OR kapanis_zamani >= acilis_zamani");
        });

        oturum.HasKey(o => o.Id);
        oturum.Property(o => o.Id).ValueGeneratedNever();

        oturum.Property(o => o.AcilisZamani).IsRequired();
        oturum.Property(o => o.AcanKullaniciId).IsRequired();

        oturum.Property(o => o.AcilisNakdi)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        oturum.Property(o => o.OtomatikAcildi).IsRequired();
        oturum.Property(o => o.KapanisZamani);
        oturum.Property(o => o.KapatanKullaniciId);

        oturum.Property(o => o.SayilanNakit)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik);

        oturum.Property(o => o.PosToplami)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik);

        oturum.Property(o => o.KapanisAciklamasi)
            .HasMaxLength(KasaOturumu.AciklamaEnFazlaUzunluk);

        oturum.Ignore(o => o.AcikMi);
        oturum.Ignore(o => o.AcilisGunu);
        oturum.Ignore(o => o.NakitGirisToplami);
        oturum.Ignore(o => o.NakitCikisToplami);
        oturum.Ignore(o => o.BeklenenNakit);
        oturum.Ignore(o => o.KasadakiNakit);
        oturum.Ignore(o => o.KartToplami);
        oturum.Ignore(o => o.NakitSatisToplami);
        oturum.Ignore(o => o.KartSatisToplami);
        oturum.Ignore(o => o.TahsilatToplami);
        oturum.Ignore(o => o.MasrafToplami);
        oturum.Ignore(o => o.ParaCekmeToplami);
        oturum.Ignore(o => o.ParaYatirmaToplami);
        oturum.Ignore(o => o.SayimFarki);
        oturum.Ignore(o => o.FarkTuru);
        oturum.Ignore(o => o.FarkTutari);
        oturum.Ignore(o => o.PosFarki);

        oturum.HasMany(o => o.Hareketler)
            .WithOne()
            .HasForeignKey(h => h.KasaOturumuId)
            .OnDelete(DeleteBehavior.Restrict);
        oturum.Navigation(o => o.Hareketler)
            .HasField("_hareketler")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        oturum.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(o => o.AcanKullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        oturum.HasOne<Kullanici>()
            .WithMany()
            .HasForeignKey(o => o.KapatanKullaniciId)
            .OnDelete(DeleteBehavior.Restrict);

        oturum.HasIndex(o => o.AcilisZamani);
        oturum.HasIndex(o => o.AcanKullaniciId);
        oturum.HasIndex(o => o.KapatanKullaniciId);
        oturum.HasIndex(o => o.KapanisZamani, TekAcikKasaIndeksi)
            .HasDatabaseName(TekAcikKasaIndeksi)
            .IsUnique()
            .AreNullsDistinct(false)
            .HasFilter("kapanis_zamani IS NULL");
    }
}
