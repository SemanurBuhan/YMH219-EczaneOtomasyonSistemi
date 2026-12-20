using Liganta.Core.Hastalar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class HastaEslemesi : IEntityTypeConfiguration<Hasta>
{
    public const string AdSoyadAramaIndeksi = "ix_hastalar_ad_soyad_trgm";

    public const string TcBicimiAdi = "ck_hastalar_tc_kimlik_no_bicimi";

    public const string TcBicimi = "tc_kimlik_no ~ '^[1-9][0-9]{10}$'";

    public const string TelefonBicimiAdi = "ck_hastalar_telefon_bicimi";

    public const string TelefonBicimi = "telefon ~ '^[2-9][0-9]{9}$'";

    public void Configure(EntityTypeBuilder<Hasta> hasta)
    {
        hasta.ToTable("hastalar", EslemeSabitleri.CariSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_hastalar_sms_izni_kosullari", "NOT sms_izni OR (telefon IS NOT NULL AND kvkk_riza_zamani IS NOT NULL)");
        });

        hasta.HasKey(h => h.Id);
        hasta.Property(h => h.Id).ValueGeneratedNever();

        hasta.Property(h => h.AdSoyad)
            .HasField("_adSoyad")
            .HasMaxLength(Hasta.AdSoyadEnFazlaUzunluk)
            .IsRequired();

        hasta.Property(h => h.TcKimlikNo)
            .HasConversion(tc => tc!.Deger, deger => TcKimlikNo.Olustur(deger))
            .HasMaxLength(TcKimlikNo.Uzunluk)
            .IsFixedLength();
        hasta.HasIndex(h => h.TcKimlikNo).IsUnique();

        hasta.Property(h => h.Telefon)
            .HasConversion(telefon => telefon!.Deger, deger => TelefonNumarasi.Olustur(deger))
            .HasMaxLength(TelefonNumarasi.Uzunluk);
        hasta.HasIndex(h => h.Telefon);

        hasta.Property(h => h.DogumTarihi);
        hasta.Property(h => h.KayitZamani).IsRequired();
        hasta.Property(h => h.KvkkRizaZamani);
        hasta.Property(h => h.KvkkRizaSekli).HasMaxLength(Hasta.RizaSekliEnFazlaUzunluk);
        hasta.Property(h => h.SmsIzni).IsRequired();
        hasta.Property(h => h.Aktif).IsRequired();

        hasta.Ignore(h => h.KvkkRizasiVarMi);
        hasta.Ignore(h => h.KisaAd);
    }
}
