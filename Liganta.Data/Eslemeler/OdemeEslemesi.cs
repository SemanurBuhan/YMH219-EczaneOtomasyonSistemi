using Liganta.Core.Satislar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liganta.Data.Eslemeler;

internal sealed class OdemeEslemesi : IEntityTypeConfiguration<Odeme>
{
    public void Configure(EntityTypeBuilder<Odeme> odeme)
    {
        odeme.ToTable("odemeler", EslemeSabitleri.SatisSemasi, tablo =>
        {
            tablo.HasCheckConstraint("ck_odemeler_tutar_pozitif", "tutar > 0");
            tablo.HasCheckConstraint("ck_odemeler_kart_onay_kodu", "odeme_tipi <> 'Kart' OR pos_onay_kodu IS NOT NULL");
        });

        odeme.HasKey(o => o.Id);
        odeme.Property(o => o.Id).ValueGeneratedNever();

        odeme.Property(o => o.SatisId).IsRequired();

        odeme.Property(o => o.OdemeTipi)
            .HasConversion<string>()
            .HasMaxLength(EslemeSabitleri.EnumUzunlugu)
            .IsRequired();

        odeme.Property(o => o.Tutar)
            .HasPrecision(EslemeSabitleri.ParaHassasiyeti, EslemeSabitleri.ParaOndalik)
            .IsRequired();

        odeme.Property(o => o.Tarih).IsRequired();

        odeme.Property(o => o.PosOnayKodu)
            .HasMaxLength(Odeme.OnayKoduEnFazlaUzunluk);

        odeme.Ignore(o => o.OdemeTipiAdi);

        odeme.HasIndex(o => o.SatisId);
        odeme.HasIndex(o => new { o.OdemeTipi, o.Tarih });
    }
}
