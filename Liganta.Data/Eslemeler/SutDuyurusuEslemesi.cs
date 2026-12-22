using Liganta.Core.Kimlik;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class SutDuyurusuEslemesi : IEntityTypeConfiguration<SutDuyurusu>
{
    public void Configure(EntityTypeBuilder<SutDuyurusu> duyuru)
    {
        duyuru.ToTable("sut_duyurulari", EslemeSabitleri.KuralSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_sut_duyurulari_yururluk", "yururluk_tarihi >= yayin_tarihi");
            tablo.HasCheckConstraint("ck_sut_duyurulari_karar", "(durum = 'Bekliyor') = (karar_zamani IS NULL)");
        });

        duyuru.HasKey(d => d.Id);
        duyuru.Property(d => d.Id).ValueGeneratedNever();
        duyuru.Property(d => d.KaynakNo).HasField("_kaynakNo").HasMaxLength(SutDuyurusu.KaynakNoEnFazlaUzunluk).IsRequired();
        duyuru.Property(d => d.Tur).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        duyuru.Property(d => d.YayinTarihi).IsRequired();
        duyuru.Property(d => d.Baslik).HasField("_baslik").HasMaxLength(SutDuyurusu.BaslikEnFazlaUzunluk).IsRequired();
        duyuru.Property(d => d.NeDegisti).HasField("_neDegisti").HasMaxLength(SutDuyurusu.OzetEnFazlaUzunluk).IsRequired();
        duyuru.Property(d => d.KimiEtkiler).HasField("_kimiEtkiler").HasMaxLength(SutDuyurusu.OzetEnFazlaUzunluk).IsRequired();
        duyuru.Property(d => d.YururlukTarihi).IsRequired();
        duyuru.Property(d => d.AsilMetin).HasField("_asilMetin").HasMaxLength(SutDuyurusu.AsilMetinEnFazlaUzunluk).IsRequired();
        duyuru.Property(d => d.KuralId).IsRequired();
        duyuru.Property(d => d.OncekiKuralId);
        duyuru.Property(d => d.Durum).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        duyuru.Property(d => d.AlinmaZamani).IsRequired();
        duyuru.Property(d => d.KararZamani);
        duyuru.Property(d => d.KararVerenKullaniciId);
        duyuru.Property(d => d.RetNedeni).HasMaxLength(SutDuyurusu.RetNedeniEnFazlaUzunluk);

        duyuru.Ignore(d => d.KaynakAdi);

        duyuru.HasOne<SutKurali>().WithMany().HasForeignKey(d => d.KuralId).OnDelete(DeleteBehavior.Restrict);
        duyuru.HasOne<SutKurali>().WithMany().HasForeignKey(d => d.OncekiKuralId).OnDelete(DeleteBehavior.Restrict);
        duyuru.HasOne<Kullanici>().WithMany().HasForeignKey(d => d.KararVerenKullaniciId).OnDelete(DeleteBehavior.Restrict);

        duyuru.HasIndex(d => d.KaynakNo).IsUnique();
        duyuru.HasIndex(d => d.KuralId).IsUnique();
        duyuru.HasIndex(d => d.OncekiKuralId);
        duyuru.HasIndex(d => d.KararVerenKullaniciId);
        duyuru.HasIndex(d => d.Durum);
    }
}
