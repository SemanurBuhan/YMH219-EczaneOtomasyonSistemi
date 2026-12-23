using Liganta.Core.Its;
using Liganta.Core.Stok;
using Liganta.Data.Its;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class ItsSimulatorKutusuEslemesi : IEntityTypeConfiguration<ItsSimulatorKutusu>
{
    public void Configure(EntityTypeBuilder<ItsSimulatorKutusu> kutu)
    {
        kutu.ToTable("simulator_kutulari", EslemeSabitleri.ItsSemasi);
        kutu.HasKey(k => new { k.Gtin, k.SeriNo });
        kutu.Property(k => k.Gtin).HasMaxLength(EslemeSabitleri.BarkodUzunlugu);
        kutu.Property(k => k.SeriNo).HasMaxLength(KarekodKutu.SeriNoEnFazlaUzunluk);
        kutu.Property(k => k.PartiNo).HasMaxLength(KarekodKutu.PartiNoEnFazlaUzunluk).IsRequired();
        kutu.Property(k => k.SonKullanmaTarihi).IsRequired();
        kutu.Property(k => k.Durum).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
    }
}

internal sealed class ItsBildirimiEslemesi : IEntityTypeConfiguration<ItsBildirimi>
{
    public void Configure(EntityTypeBuilder<ItsBildirimi> bildirim)
    {
        bildirim.ToTable("bildirimler", EslemeSabitleri.ItsSemasi);
        bildirim.HasKey(b => b.Id);
        bildirim.Property(b => b.Id).ValueGeneratedNever();
        bildirim.Property(b => b.Tur).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        bildirim.Property(b => b.Durum).HasConversion<string>().HasMaxLength(EslemeSabitleri.EnumUzunlugu).IsRequired();
        bildirim.Property(b => b.Gtin).HasMaxLength(EslemeSabitleri.BarkodUzunlugu).IsRequired();
        bildirim.Property(b => b.SeriNo).HasMaxLength(KarekodKutu.SeriNoEnFazlaUzunluk).IsRequired();
        bildirim.Property(b => b.PartiNo).HasMaxLength(KarekodKutu.PartiNoEnFazlaUzunluk).IsRequired();
        bildirim.Property(b => b.SonHata).HasMaxLength(ItsBildirimi.NedenEnFazlaUzunluk);
        bildirim.Ignore(b => b.Istek);
        bildirim.HasOne<KarekodKutu>().WithMany().HasForeignKey(b => b.KarekodKutuId).OnDelete(DeleteBehavior.Restrict);
        bildirim.HasIndex(b => b.KarekodKutuId);
        bildirim.HasIndex(b => new { b.Durum, b.OlusturmaZamani });
    }
}

internal sealed class ItsKarsilastirmaKaydiEslemesi : IEntityTypeConfiguration<ItsKarsilastirmaKaydi>
{
    public void Configure(EntityTypeBuilder<ItsKarsilastirmaKaydi> kayit)
    {
        kayit.ToTable("karsilastirmalar", EslemeSabitleri.ItsSemasi);
        kayit.HasKey(k => k.Id);
        kayit.Property(k => k.Id).ValueGeneratedNever();
        kayit.HasIndex(k => k.Zaman);
    }
}
