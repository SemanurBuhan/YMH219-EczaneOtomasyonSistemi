using System;
using Liganta.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Liganta.Data.Migrations
{
    [DbContext(typeof(LigantaDbContext))]
    [Migration("20261224155617_DenetimZinciri")]
    partial class DenetimZinciri
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.16")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("Liganta.Core.Cariler.CariHareket", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Aciklama")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("aciklama");

                    b.Property<Guid>("CariHesapId")
                        .HasColumnType("uuid")
                        .HasColumnName("cari_hesap_id");

                    b.Property<Guid>("KullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kullanici_id");

                    b.Property<Guid?>("SatisId")
                        .HasColumnType("uuid")
                        .HasColumnName("satis_id");

                    b.Property<DateTime>("Tarih")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("tarih");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.Property<decimal>("Tutar")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("tutar");

                    b.HasKey("Id")
                        .HasName("pk_hareketler");

                    b.HasIndex("KullaniciId")
                        .HasDatabaseName("ix_hareketler_kullanici_id");

                    b.HasIndex("SatisId")
                        .HasDatabaseName("ix_hareketler_satis_id");

                    b.HasIndex("CariHesapId", "Tarih")
                        .HasDatabaseName("ix_hareketler_cari_hesap_id_tarih");

                    b.HasIndex(new[] { "SatisId", "Tur" }, "ux_hareketler_satis_id_tur")
                        .IsUnique()
                        .HasDatabaseName("ux_hareketler_satis_id_tur")
                        .HasFilter("tur IN ('VeresiyeSatis', 'KurumSatisi')");

                    b.ToTable("hareketler", "cari", t =>
                        {
                            t.HasCheckConstraint("ck_hareketler_satis_bagi", "(tur IN ('VeresiyeSatis', 'KurumSatisi', 'SatisIadesi')) = (satis_id IS NOT NULL)");

                            t.HasCheckConstraint("ck_hareketler_tutar_pozitif", "tutar > 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Cariler.CariHesap", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateTime>("AcilisZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("acilis_zamani");

                    b.Property<bool>("Aktif")
                        .HasColumnType("boolean")
                        .HasColumnName("aktif");

                    b.Property<decimal>("Bakiye")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("bakiye");

                    b.Property<Guid?>("HastaId")
                        .HasColumnType("uuid")
                        .HasColumnName("hasta_id");

                    b.Property<decimal?>("KrediLimiti")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("kredi_limiti");

                    b.Property<string>("KurumAdi")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("kurum_adi");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.HasKey("Id")
                        .HasName("pk_hesaplar");

                    b.HasIndex("Bakiye")
                        .HasDatabaseName("ix_hesaplar_borclu_bakiye")
                        .HasFilter("bakiye > 0");

                    b.HasIndex("HastaId")
                        .IsUnique()
                        .HasDatabaseName("ix_hesaplar_hasta_id");

                    b.ToTable("hesaplar", "cari", t =>
                        {
                            t.HasCheckConstraint("ck_hesaplar_bakiye_negatif_degil", "bakiye >= 0");

                            t.HasCheckConstraint("ck_hesaplar_hasta_hesabi", "(tur = 'Hasta') = (hasta_id IS NOT NULL) AND (tur <> 'Hasta' OR kredi_limiti IS NOT NULL)");

                            t.HasCheckConstraint("ck_hesaplar_kredi_limiti_negatif_degil", "kredi_limiti >= 0");

                            t.HasCheckConstraint("ck_hesaplar_kurum_adi", "(tur = 'Kurum') = (kurum_adi IS NOT NULL)");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Denetim.DenetimKaydi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Aciklama")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("aciklama");

                    b.Property<int>("Islem")
                        .HasColumnType("integer")
                        .HasColumnName("islem");

                    b.Property<string>("KullaniciAdi")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("kullanici_adi");

                    b.Property<Guid?>("KullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kullanici_id");

                    b.Property<string>("OncekiOzet")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)")
                        .HasColumnName("onceki_ozet");

                    b.Property<string>("Ozet")
                        .IsRequired()
                        .HasMaxLength(64)
                        .HasColumnType("character varying(64)")
                        .HasColumnName("ozet");

                    b.Property<short>("OzetSurumu")
                        .HasColumnType("smallint")
                        .HasColumnName("ozet_surumu");

                    b.Property<long>("Sira")
                        .HasColumnType("bigint")
                        .HasColumnName("sira");

                    b.Property<DateTime>("Tarih")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("tarih");

                    b.HasKey("Id")
                        .HasName("pk_denetim_kayitlari");

                    b.HasIndex("KullaniciId")
                        .HasDatabaseName("ix_denetim_kayitlari_kullanici_id");

                    b.HasIndex("Sira")
                        .IsUnique()
                        .HasDatabaseName("ix_denetim_kayitlari_sira");

                    b.HasIndex("Tarih")
                        .HasDatabaseName("ix_denetim_kayitlari_tarih");

                    b.ToTable("denetim_kayitlari", "kimlik");
                });

            modelBuilder.Entity("Liganta.Core.Eczane.EczaneBilgisi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Ad")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("ad");

                    b.Property<string>("Il")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("il");

                    b.Property<string>("Ilce")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("ilce");

                    b.Property<int>("KronikBitisEsigiGun")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer")
                        .HasDefaultValue(15)
                        .HasColumnName("kronik_bitis_esigi_gun");

                    b.Property<DateTime>("OlusturmaTarihi")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("olusturma_tarihi");

                    b.HasKey("Id")
                        .HasName("pk_eczane");

                    b.ToTable("eczane", "kimlik");
                });

            modelBuilder.Entity("Liganta.Core.GidenKutusu.GidenMesaj", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<int>("DenemeSayisi")
                        .HasColumnType("integer")
                        .HasColumnName("deneme_sayisi");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<DateTime?>("GonderimZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("gonderim_zamani");

                    b.Property<string>("Icerik")
                        .IsRequired()
                        .HasColumnType("jsonb")
                        .HasColumnName("icerik");

                    b.Property<Guid>("IlgiliKayitId")
                        .HasColumnType("uuid")
                        .HasColumnName("ilgili_kayit_id");

                    b.Property<DateTime>("OlusturmaZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("olusturma_zamani");

                    b.Property<DateTime>("SiradakiDenemeZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("siradaki_deneme_zamani");

                    b.Property<DateTime?>("SonDenemeZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_deneme_zamani");

                    b.Property<string>("SonHata")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("son_hata");

                    b.Property<string>("Sonuc")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("sonuc");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.HasKey("Id")
                        .HasName("pk_giden_mesajlar");

                    b.HasIndex("IlgiliKayitId")
                        .HasDatabaseName("ix_giden_mesajlar_ilgili_kayit_id");

                    b.HasIndex("OlusturmaZamani", "Id")
                        .HasDatabaseName("ix_giden_mesajlar_bekleyen_sirasi")
                        .HasFilter("durum = 'Bekliyor'");

                    b.ToTable("giden_mesajlar", "mesaj", t =>
                        {
                            t.HasCheckConstraint("ck_giden_mesajlar_deneme_sayisi_negatif_degil", "deneme_sayisi >= 0");

                            t.HasCheckConstraint("ck_giden_mesajlar_sonuclanan_zamanli", "durum = 'Bekliyor' OR gonderim_zamani IS NOT NULL");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Hastalar.Hasta", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("AdSoyad")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("ad_soyad");

                    b.Property<bool>("Aktif")
                        .HasColumnType("boolean")
                        .HasColumnName("aktif");

                    b.Property<DateOnly?>("DogumTarihi")
                        .HasColumnType("date")
                        .HasColumnName("dogum_tarihi");

                    b.Property<DateTime>("KayitZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kayit_zamani");

                    b.Property<string>("KvkkRizaSekli")
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)")
                        .HasColumnName("kvkk_riza_sekli");

                    b.Property<DateTime?>("KvkkRizaZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kvkk_riza_zamani");

                    b.Property<bool>("SmsIzni")
                        .HasColumnType("boolean")
                        .HasColumnName("sms_izni");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<string>("TcOzeti")
                        .HasMaxLength(64)
                        .HasColumnType("character(64)")
                        .HasColumnName("tc_ozeti")
                        .IsFixedLength();

                    b.Property<string>("TcSifreli")
                        .HasMaxLength(120)
                        .HasColumnType("character varying(120)")
                        .HasColumnName("tc_sifreli");

                    b.Property<string>("Telefon")
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)")
                        .HasColumnName("telefon");

                    b.HasKey("Id")
                        .HasName("pk_hastalar");

                    b.HasIndex("TcOzeti")
                        .IsUnique()
                        .HasDatabaseName("ix_hastalar_tc_ozeti");

                    b.HasIndex("Telefon")
                        .HasDatabaseName("ix_hastalar_telefon");

                    b.ToTable("hastalar", "cari", t =>
                        {
                            t.HasCheckConstraint("ck_hastalar_sms_izni_kosullari", "NOT sms_izni OR (telefon IS NOT NULL AND kvkk_riza_zamani IS NOT NULL)");

                            t.HasCheckConstraint("ck_hastalar_tc_ozeti_bicimi", "(tc_ozeti IS NULL AND tc_sifreli IS NULL) OR (tc_ozeti ~ '^[0-9a-f]{64}$' AND tc_sifreli IS NOT NULL)");

                            t.HasCheckConstraint("ck_hastalar_telefon_bicimi", "telefon ~ '^[2-9][0-9]{9}$'");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Hastalar.KronikIlac", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<bool>("Aktif")
                        .HasColumnType("boolean")
                        .HasColumnName("aktif");

                    b.Property<Guid>("HastaId")
                        .HasColumnType("uuid")
                        .HasColumnName("hasta_id");

                    b.Property<string>("IlacAdi")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("character varying(150)")
                        .HasColumnName("ilac_adi");

                    b.Property<int>("KullanimSuresiGun")
                        .HasColumnType("integer")
                        .HasColumnName("kullanim_suresi_gun");

                    b.Property<DateOnly?>("RaporBitisTarihi")
                        .HasColumnType("date")
                        .HasColumnName("rapor_bitis_tarihi");

                    b.Property<DateOnly>("SonAlimTarihi")
                        .HasColumnType("date")
                        .HasColumnName("son_alim_tarihi");

                    b.Property<Guid?>("UrunId")
                        .HasColumnType("uuid")
                        .HasColumnName("urun_id");

                    b.HasKey("Id")
                        .HasName("pk_kronik_ilaclar");

                    b.HasIndex("HastaId")
                        .HasDatabaseName("ix_kronik_ilaclar_hasta_id");

                    b.HasIndex("SonAlimTarihi")
                        .HasDatabaseName("ix_kronik_ilaclar_aktif_son_alim")
                        .HasFilter("aktif");

                    b.HasIndex("UrunId")
                        .HasDatabaseName("ix_kronik_ilaclar_urun_id");

                    b.ToTable("kronik_ilaclar", "cari", t =>
                        {
                            t.HasCheckConstraint("ck_kronik_ilaclar_kullanim_suresi", "kullanim_suresi_gun BETWEEN 1 AND 365");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Its.BozukKarekod", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("DepoAdi")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("depo_adi");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<DateTime>("KayitZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kayit_zamani");

                    b.Property<Guid>("KullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kullanici_id");

                    b.Property<string>("Not")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("not");

                    b.Property<DateTime?>("SonDurumZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_durum_zamani");

                    b.Property<string>("Sorun")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("sorun");

                    b.Property<Guid>("UrunId")
                        .HasColumnType("uuid")
                        .HasColumnName("urun_id");

                    b.HasKey("Id")
                        .HasName("pk_bozuk_karekodlar");

                    b.HasIndex("KullaniciId")
                        .HasDatabaseName("ix_bozuk_karekodlar_kullanici_id");

                    b.HasIndex("UrunId")
                        .HasDatabaseName("ix_bozuk_karekodlar_urun_id");

                    b.ToTable("bozuk_karekodlar", "its");
                });

            modelBuilder.Entity("Liganta.Core.Its.Deaktivasyon", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Aciklama")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("aciklama");

                    b.Property<Guid>("KarekodKutuId")
                        .HasColumnType("uuid")
                        .HasColumnName("karekod_kutu_id");

                    b.Property<Guid>("KullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kullanici_id");

                    b.Property<string>("Neden")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("neden");

                    b.Property<DateTime>("Zaman")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("zaman");

                    b.HasKey("Id")
                        .HasName("pk_deaktivasyonlar");

                    b.HasIndex("KarekodKutuId")
                        .IsUnique()
                        .HasDatabaseName("ix_deaktivasyonlar_karekod_kutu_id");

                    b.HasIndex("KullaniciId")
                        .HasDatabaseName("ix_deaktivasyonlar_kullanici_id");

                    b.ToTable("deaktivasyonlar", "its");
                });

            modelBuilder.Entity("Liganta.Core.Its.ItsBildirimi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<int>("DenemeSayisi")
                        .HasColumnType("integer")
                        .HasColumnName("deneme_sayisi");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<string>("Gtin")
                        .IsRequired()
                        .HasMaxLength(14)
                        .HasColumnType("character varying(14)")
                        .HasColumnName("gtin");

                    b.Property<Guid>("KarekodKutuId")
                        .HasColumnType("uuid")
                        .HasColumnName("karekod_kutu_id");

                    b.Property<DateTime>("OlusturmaZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("olusturma_zamani");

                    b.Property<string>("PartiNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("parti_no");

                    b.Property<string>("SeriNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("seri_no");

                    b.Property<DateTime?>("SonDenemeZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_deneme_zamani");

                    b.Property<string>("SonHata")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("son_hata");

                    b.Property<DateOnly>("SonKullanmaTarihi")
                        .HasColumnType("date")
                        .HasColumnName("son_kullanma_tarihi");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.HasKey("Id")
                        .HasName("pk_bildirimler");

                    b.HasIndex("KarekodKutuId")
                        .HasDatabaseName("ix_bildirimler_karekod_kutu_id");

                    b.HasIndex("Durum", "OlusturmaZamani")
                        .HasDatabaseName("ix_bildirimler_durum_olusturma_zamani");

                    b.ToTable("bildirimler", "its");
                });

            modelBuilder.Entity("Liganta.Core.Its.ItsKarsilastirmaKaydi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<int>("FarkSayisi")
                        .HasColumnType("integer")
                        .HasColumnName("fark_sayisi");

                    b.Property<int>("KutuSayisi")
                        .HasColumnType("integer")
                        .HasColumnName("kutu_sayisi");

                    b.Property<bool>("Otomatik")
                        .HasColumnType("boolean")
                        .HasColumnName("otomatik");

                    b.Property<DateTime>("Zaman")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("zaman");

                    b.HasKey("Id")
                        .HasName("pk_karsilastirmalar");

                    b.HasIndex("Zaman")
                        .HasDatabaseName("ix_karsilastirmalar_zaman");

                    b.ToTable("karsilastirmalar", "its");
                });

            modelBuilder.Entity("Liganta.Core.Kasalar.KasaHareketi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Aciklama")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("aciklama");

                    b.Property<Guid?>("CariHesapId")
                        .HasColumnType("uuid")
                        .HasColumnName("cari_hesap_id");

                    b.Property<Guid>("KasaOturumuId")
                        .HasColumnType("uuid")
                        .HasColumnName("kasa_oturumu_id");

                    b.Property<Guid>("KullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kullanici_id");

                    b.Property<Guid?>("SatisId")
                        .HasColumnType("uuid")
                        .HasColumnName("satis_id");

                    b.Property<DateTime>("Tarih")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("tarih");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.Property<decimal>("Tutar")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("tutar");

                    b.HasKey("Id")
                        .HasName("pk_kasa_hareketleri");

                    b.HasIndex("CariHesapId")
                        .HasDatabaseName("ix_kasa_hareketleri_cari_hesap_id");

                    b.HasIndex("KullaniciId")
                        .HasDatabaseName("ix_kasa_hareketleri_kullanici_id");

                    b.HasIndex("KasaOturumuId", "Tarih")
                        .HasDatabaseName("ix_kasa_hareketleri_kasa_oturumu_id_tarih");

                    b.HasIndex(new[] { "SatisId", "Tur" }, "ux_kasa_hareketleri_satis_id_tur")
                        .IsUnique()
                        .HasDatabaseName("ux_kasa_hareketleri_satis_id_tur")
                        .HasFilter("satis_id IS NOT NULL");

                    b.ToTable("kasa_hareketleri", "satis", t =>
                        {
                            t.HasCheckConstraint("ck_kasa_hareketleri_cari_yalniz_tahsilatta", "cari_hesap_id IS NULL OR tur IN ('NakitTahsilat', 'KartTahsilat')");

                            t.HasCheckConstraint("ck_kasa_hareketleri_satis_bagi", "(tur IN ('NakitSatis', 'KartSatis')) = (satis_id IS NOT NULL)");

                            t.HasCheckConstraint("ck_kasa_hareketleri_tutar_pozitif", "tutar > 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Kasalar.KasaOturumu", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<Guid>("AcanKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("acan_kullanici_id");

                    b.Property<decimal>("AcilisNakdi")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("acilis_nakdi");

                    b.Property<DateTime>("AcilisZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("acilis_zamani");

                    b.Property<string>("KapanisAciklamasi")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("kapanis_aciklamasi");

                    b.Property<DateTime?>("KapanisZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kapanis_zamani");

                    b.Property<Guid?>("KapatanKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kapatan_kullanici_id");

                    b.Property<bool>("OtomatikAcildi")
                        .HasColumnType("boolean")
                        .HasColumnName("otomatik_acildi");

                    b.Property<decimal?>("PosToplami")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("pos_toplami");

                    b.Property<decimal?>("SayilanNakit")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("sayilan_nakit");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id")
                        .HasName("pk_kasa_oturumlari");

                    b.HasIndex("AcanKullaniciId")
                        .HasDatabaseName("ix_kasa_oturumlari_acan_kullanici_id");

                    b.HasIndex("AcilisZamani")
                        .HasDatabaseName("ix_kasa_oturumlari_acilis_zamani");

                    b.HasIndex("KapatanKullaniciId")
                        .HasDatabaseName("ix_kasa_oturumlari_kapatan_kullanici_id");

                    b.HasIndex(new[] { "KapanisZamani" }, "ux_kasa_oturumlari_tek_acik_kasa")
                        .IsUnique()
                        .HasDatabaseName("ux_kasa_oturumlari_tek_acik_kasa")
                        .HasFilter("kapanis_zamani IS NULL");

                    NpgsqlIndexBuilderExtensions.AreNullsDistinct(b.HasIndex(new[] { "KapanisZamani" }, "ux_kasa_oturumlari_tek_acik_kasa"), false);

                    b.ToTable("kasa_oturumlari", "satis", t =>
                        {
                            t.HasCheckConstraint("ck_kasa_oturumlari_acilis_nakdi_negatif_degil", "acilis_nakdi >= 0");

                            t.HasCheckConstraint("ck_kasa_oturumlari_kapanis_acilistan_sonra", "kapanis_zamani IS NULL OR kapanis_zamani >= acilis_zamani");

                            t.HasCheckConstraint("ck_kasa_oturumlari_kapanis_butun", "(kapanis_zamani IS NULL) = (kapatan_kullanici_id IS NULL) AND (kapanis_zamani IS NULL) = (sayilan_nakit IS NULL)");

                            t.HasCheckConstraint("ck_kasa_oturumlari_pos_toplami_negatif_degil", "pos_toplami >= 0");

                            t.HasCheckConstraint("ck_kasa_oturumlari_sayilan_nakit_negatif_degil", "sayilan_nakit >= 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Kimlik.Kullanici", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("AdSoyad")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("ad_soyad");

                    b.Property<bool>("Aktif")
                        .HasColumnType("boolean")
                        .HasColumnName("aktif");

                    b.Property<int>("HataliGirisSayisi")
                        .HasColumnType("integer")
                        .HasColumnName("hatali_giris_sayisi");

                    b.Property<DateTime?>("KilitBitisZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kilit_bitis_zamani");

                    b.Property<string>("KullaniciAdi")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("kullanici_adi");

                    b.Property<DateTime>("OlusturmaTarihi")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("olusturma_tarihi");

                    b.Property<string>("ParolaOzeti")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("parola_ozeti");

                    b.Property<int>("Rol")
                        .HasColumnType("integer")
                        .HasColumnName("rol");

                    b.Property<DateTime?>("SonGirisTarihi")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_giris_tarihi");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.HasKey("Id")
                        .HasName("pk_kullanicilar");

                    b.HasIndex("KullaniciAdi")
                        .IsUnique()
                        .HasDatabaseName("ix_kullanicilar_kullanici_adi");

                    b.ToTable("kullanicilar", "kimlik", t =>
                        {
                            t.HasCheckConstraint("ck_kullanicilar_kullanici_adi_kucuk_harf", "kullanici_adi ~ '^[a-z0-9]+(\\.[a-z0-9]+)*$'");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Receteler.EslenenKutu", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<decimal>("BirimFiyat")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("birim_fiyat");

                    b.Property<DateTime>("EslemeZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("esleme_zamani");

                    b.Property<string>("HamKarekod")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("ham_karekod");

                    b.Property<Guid>("KarekodKutuId")
                        .HasColumnType("uuid")
                        .HasColumnName("karekod_kutu_id");

                    b.Property<Guid>("ReceteKalemiId")
                        .HasColumnType("uuid")
                        .HasColumnName("recete_kalemi_id");

                    b.Property<string>("UrunAdi")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("urun_adi");

                    b.Property<Guid>("UrunId")
                        .HasColumnType("uuid")
                        .HasColumnName("urun_id");

                    b.HasKey("Id")
                        .HasName("pk_eslenen_kutular");

                    b.HasIndex("KarekodKutuId")
                        .HasDatabaseName("ix_eslenen_kutular_karekod_kutu_id");

                    b.HasIndex("ReceteKalemiId")
                        .HasDatabaseName("ix_eslenen_kutular_recete_kalemi_id");

                    b.HasIndex("UrunId")
                        .HasDatabaseName("ix_eslenen_kutular_urun_id");

                    b.ToTable("eslenen_kutular", "recete", t =>
                        {
                            t.HasCheckConstraint("ck_eslenen_kutular_birim_fiyat_negatif_degil", "birim_fiyat >= 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Receteler.Rapor", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateOnly>("Baslangic")
                        .HasColumnType("date")
                        .HasColumnName("baslangic");

                    b.Property<DateOnly>("Bitis")
                        .HasColumnType("date")
                        .HasColumnName("bitis");

                    b.Property<string>("Doz")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("doz");

                    b.Property<Guid>("HastaId")
                        .HasColumnType("uuid")
                        .HasColumnName("hasta_id");

                    b.Property<string>("RaporNo")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("rapor_no");

                    b.Property<string>("TaniAdi")
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("tani_adi");

                    b.Property<string>("TaniKodu")
                        .IsRequired()
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)")
                        .HasColumnName("tani_kodu");

                    b.HasKey("Id")
                        .HasName("pk_raporlar");

                    b.HasIndex("HastaId", "RaporNo")
                        .IsUnique()
                        .HasDatabaseName("ix_raporlar_hasta_id_rapor_no");

                    b.ToTable("raporlar", "recete", t =>
                        {
                            t.HasCheckConstraint("ck_raporlar_tarih_sirasi", "bitis >= baslangic");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Receteler.Recete", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("DoktorAdi")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("doktor_adi");

                    b.Property<string>("DoktorBransi")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("doktor_bransi");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<string>("EReceteNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("e_recete_no");

                    b.Property<bool>("ElleGirildi")
                        .HasColumnType("boolean")
                        .HasColumnName("elle_girildi");

                    b.Property<Guid>("HastaId")
                        .HasColumnType("uuid")
                        .HasColumnName("hasta_id");

                    b.Property<string>("KatilimStatusu")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("katilim_statusu");

                    b.Property<Guid>("KaydedenKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kaydeden_kullanici_id");

                    b.Property<DateTime>("KayitZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kayit_zamani");

                    b.Property<string>("Kurum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("kurum");

                    b.Property<string>("ProvizyonNo")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("provizyon_no");

                    b.Property<decimal>("ReceteKatilimPayi")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("recete_katilim_payi");

                    b.Property<string>("ReceteTuru")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("recete_turu");

                    b.Property<string>("RetNedeni")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("ret_nedeni");

                    b.Property<Guid?>("SatisId")
                        .HasColumnType("uuid")
                        .HasColumnName("satis_id");

                    b.Property<DateTime>("SonIslemZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_islem_zamani");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<DateOnly>("Tarih")
                        .HasColumnType("date")
                        .HasColumnName("tarih");

                    b.HasKey("Id")
                        .HasName("pk_receteler");

                    b.HasIndex("Durum")
                        .HasDatabaseName("ix_receteler_durum");

                    b.HasIndex("EReceteNo")
                        .IsUnique()
                        .HasDatabaseName("ix_receteler_e_recete_no");

                    b.HasIndex("KaydedenKullaniciId")
                        .HasDatabaseName("ix_receteler_kaydeden_kullanici_id");

                    b.HasIndex("SatisId")
                        .HasDatabaseName("ix_receteler_satis_id");

                    b.HasIndex("HastaId", "Tarih")
                        .HasDatabaseName("ix_receteler_hasta_id_tarih");

                    b.ToTable("receteler", "recete", t =>
                        {
                            t.HasCheckConstraint("ck_receteler_karsilanan_provizyonlu", "durum <> 'Karsilandi' OR provizyon_no IS NOT NULL");

                            t.HasCheckConstraint("ck_receteler_recete_katilim_payi_negatif_degil", "recete_katilim_payi >= 0");

                            t.HasCheckConstraint("ck_receteler_reddedilen_nedenli", "durum <> 'Reddedildi' OR ret_nedeni IS NOT NULL");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Receteler.ReceteKalemi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("AtcKodu")
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)")
                        .HasColumnName("atc_kodu");

                    b.Property<string>("Doz")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("doz");

                    b.Property<string>("EtkenMadde")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("etken_madde");

                    b.Property<string>("IlacAdi")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("ilac_adi");

                    b.Property<decimal>("KatilimPayi")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("katilim_payi");

                    b.Property<int>("KullanimSuresiGun")
                        .HasColumnType("integer")
                        .HasColumnName("kullanim_suresi_gun");

                    b.Property<int>("KutuAdedi")
                        .HasColumnType("integer")
                        .HasColumnName("kutu_adedi");

                    b.Property<Guid?>("RaporId")
                        .HasColumnType("uuid")
                        .HasColumnName("rapor_id");

                    b.Property<Guid>("ReceteId")
                        .HasColumnType("uuid")
                        .HasColumnName("recete_id");

                    b.Property<int>("SiraNo")
                        .HasColumnType("integer")
                        .HasColumnName("sira_no");

                    b.HasKey("Id")
                        .HasName("pk_recete_kalemleri");

                    b.HasIndex("RaporId")
                        .HasDatabaseName("ix_recete_kalemleri_rapor_id");

                    b.HasIndex("ReceteId", "SiraNo")
                        .IsUnique()
                        .HasDatabaseName("ix_recete_kalemleri_recete_id_sira_no");

                    b.ToTable("recete_kalemleri", "recete", t =>
                        {
                            t.HasCheckConstraint("ck_recete_kalemleri_katilim_payi_negatif_degil", "katilim_payi >= 0");

                            t.HasCheckConstraint("ck_recete_kalemleri_kullanim_suresi_aralikta", "kullanim_suresi_gun BETWEEN 1 AND 365");

                            t.HasCheckConstraint("ck_recete_kalemleri_kutu_adedi_aralikta", "kutu_adedi BETWEEN 1 AND 99");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Satislar.Odeme", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("OdemeTipi")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("odeme_tipi");

                    b.Property<string>("PosOnayKodu")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("pos_onay_kodu");

                    b.Property<Guid>("SatisId")
                        .HasColumnType("uuid")
                        .HasColumnName("satis_id");

                    b.Property<DateTime>("Tarih")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("tarih");

                    b.Property<decimal>("Tutar")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("tutar");

                    b.HasKey("Id")
                        .HasName("pk_odemeler");

                    b.HasIndex("SatisId")
                        .HasDatabaseName("ix_odemeler_satis_id");

                    b.HasIndex("OdemeTipi", "Tarih")
                        .HasDatabaseName("ix_odemeler_odeme_tipi_tarih");

                    b.ToTable("odemeler", "satis", t =>
                        {
                            t.HasCheckConstraint("ck_odemeler_kart_onay_kodu", "odeme_tipi <> 'Kart' OR pos_onay_kodu IS NOT NULL");

                            t.HasCheckConstraint("ck_odemeler_tutar_pozitif", "tutar > 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Satislar.Satis", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<bool>("CevrimdisiOlusturuldu")
                        .HasColumnType("boolean")
                        .HasColumnName("cevrimdisi_olusturuldu");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<Guid?>("HastaId")
                        .HasColumnType("uuid")
                        .HasColumnName("hasta_id");

                    b.Property<DateTime?>("KapanisTarihi")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kapanis_tarihi");

                    b.Property<Guid>("KullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kullanici_id");

                    b.Property<Guid?>("ReceteId")
                        .HasColumnType("uuid")
                        .HasColumnName("recete_id");

                    b.Property<string>("SatisNo")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("satis_no");

                    b.Property<DateTime>("SonIslemZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_islem_zamani");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<DateTime>("Tarih")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("tarih");

                    b.Property<decimal>("Toplam")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("toplam");

                    b.HasKey("Id")
                        .HasName("pk_satislar");

                    b.HasIndex("HastaId")
                        .HasDatabaseName("ix_satislar_hasta_id");

                    b.HasIndex("ReceteId")
                        .HasDatabaseName("ix_satislar_recete_id");

                    b.HasIndex("SatisNo")
                        .IsUnique()
                        .HasDatabaseName("ix_satislar_satis_no");

                    b.HasIndex("Tarih")
                        .HasDatabaseName("ix_satislar_tarih");

                    b.HasIndex("KullaniciId", "SonIslemZamani")
                        .HasDatabaseName("ix_satislar_acik_kullanici_id_son_islem_zamani")
                        .HasFilter("durum = 'Acik'");

                    b.HasIndex("KullaniciId", "Tarih")
                        .HasDatabaseName("ix_satislar_kullanici_id_tarih");

                    b.ToTable("satislar", "satis", t =>
                        {
                            t.HasCheckConstraint("ck_satislar_kapanis_durumu", "(durum = 'Acik') = (kapanis_tarihi IS NULL)");

                            t.HasCheckConstraint("ck_satislar_toplam_negatif_degil", "toplam >= 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Satislar.SatisKalemi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<decimal>("BirimFiyat")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("birim_fiyat");

                    b.Property<Guid?>("KarekodKutuId")
                        .HasColumnType("uuid")
                        .HasColumnName("karekod_kutu_id");

                    b.Property<decimal>("KatilimPayi")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("katilim_payi");

                    b.Property<int>("KdvOrani")
                        .HasColumnType("integer")
                        .HasColumnName("kdv_orani");

                    b.Property<bool>("KutuAyrildi")
                        .HasColumnType("boolean")
                        .HasColumnName("kutu_ayrildi");

                    b.Property<int>("Miktar")
                        .HasColumnType("integer")
                        .HasColumnName("miktar");

                    b.Property<Guid>("SatisId")
                        .HasColumnType("uuid")
                        .HasColumnName("satis_id");

                    b.Property<string>("UrunAdi")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("urun_adi");

                    b.Property<Guid>("UrunId")
                        .HasColumnType("uuid")
                        .HasColumnName("urun_id");

                    b.HasKey("Id")
                        .HasName("pk_satis_kalemleri");

                    b.HasIndex("KarekodKutuId")
                        .HasDatabaseName("ix_satis_kalemleri_karekod_kutu_id");

                    b.HasIndex("SatisId")
                        .HasDatabaseName("ix_satis_kalemleri_satis_id");

                    b.HasIndex("UrunId")
                        .HasDatabaseName("ix_satis_kalemleri_urun_id");

                    b.HasIndex(new[] { "KarekodKutuId" }, "ux_satis_kalemleri_kutuyu_tutan_kalem")
                        .IsUnique()
                        .HasDatabaseName("ux_satis_kalemleri_kutuyu_tutan_kalem")
                        .HasFilter("kutu_ayrildi");

                    b.ToTable("satis_kalemleri", "satis", t =>
                        {
                            t.HasCheckConstraint("ck_satis_kalemleri_ayrilan_kutu_karekodlu", "NOT kutu_ayrildi OR karekod_kutu_id IS NOT NULL");

                            t.HasCheckConstraint("ck_satis_kalemleri_birim_fiyat_negatif_degil", "birim_fiyat >= 0");

                            t.HasCheckConstraint("ck_satis_kalemleri_karekodlu_miktar_bir", "karekod_kutu_id IS NULL OR miktar = 1");

                            t.HasCheckConstraint("ck_satis_kalemleri_katilim_payi_negatif_degil", "katilim_payi >= 0");

                            t.HasCheckConstraint("ck_satis_kalemleri_kdv_orani_aralikta", "kdv_orani BETWEEN 0 AND 100");

                            t.HasCheckConstraint("ck_satis_kalemleri_miktar_pozitif", "miktar > 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Sms.SmsMesaji", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<Guid?>("GonderenKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("gonderen_kullanici_id");

                    b.Property<DateTime?>("GonderimZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("gonderim_zamani");

                    b.Property<Guid>("HastaId")
                        .HasColumnType("uuid")
                        .HasColumnName("hasta_id");

                    b.Property<string>("HataNedeni")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("hata_nedeni");

                    b.Property<string>("Metin")
                        .IsRequired()
                        .HasMaxLength(480)
                        .HasColumnType("character varying(480)")
                        .HasColumnName("metin");

                    b.Property<DateTime>("OlusturmaZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("olusturma_zamani");

                    b.Property<string>("Sablon")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("sablon");

                    b.Property<string>("Telefon")
                        .IsRequired()
                        .HasMaxLength(10)
                        .HasColumnType("character varying(10)")
                        .HasColumnName("telefon");

                    b.HasKey("Id")
                        .HasName("pk_sms_kuyrugu");

                    b.HasIndex("GonderenKullaniciId")
                        .HasDatabaseName("ix_sms_kuyrugu_gonderen_kullanici_id");

                    b.HasIndex("HastaId")
                        .HasDatabaseName("ix_sms_kuyrugu_hasta_id");

                    b.HasIndex("OlusturmaZamani")
                        .HasDatabaseName("ix_sms_kuyrugu_olusturma_zamani");

                    b.ToTable("sms_kuyrugu", "mesaj", t =>
                        {
                            t.HasCheckConstraint("ck_sms_kuyrugu_hata_nedeni", "durum <> 'Hata' OR hata_nedeni IS NOT NULL");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Stok.KarekodKutu", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<string>("Gtin")
                        .IsRequired()
                        .HasMaxLength(14)
                        .HasColumnType("character varying(14)")
                        .HasColumnName("gtin");

                    b.Property<string>("PartiNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("parti_no");

                    b.Property<string>("SeriNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("seri_no");

                    b.Property<DateTime?>("SonDurumTarihi")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("son_durum_tarihi");

                    b.Property<DateOnly>("SonKullanmaTarihi")
                        .HasColumnType("date")
                        .HasColumnName("son_kullanma_tarihi");

                    b.Property<Guid>("StokPartisiId")
                        .HasColumnType("uuid")
                        .HasColumnName("stok_partisi_id");

                    b.HasKey("Id")
                        .HasName("pk_karekod_kutulari");

                    b.HasIndex("StokPartisiId")
                        .HasDatabaseName("ix_karekod_kutulari_stok_partisi_id");

                    b.HasIndex("Gtin", "SeriNo")
                        .IsUnique()
                        .HasDatabaseName("ix_karekod_kutulari_gtin_seri_no");

                    b.ToTable("karekod_kutulari", "stok");
                });

            modelBuilder.Entity("Liganta.Core.Stok.StokHareketi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Aciklama")
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("aciklama");

                    b.Property<int>("IsaretliMiktarKolonu")
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("integer")
                        .HasColumnName("isaretli_miktar")
                        .HasComputedColumnSql("CASE WHEN tur IN ('MalKabul', 'IadeAlma', 'SayimFazlasi', 'TakasGirisi') THEN miktar ELSE -miktar END", true);

                    b.Property<int>("Miktar")
                        .HasColumnType("integer")
                        .HasColumnName("miktar");

                    b.Property<Guid?>("StokPartisiId")
                        .HasColumnType("uuid")
                        .HasColumnName("stok_partisi_id");

                    b.Property<DateTime>("Tarih")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("tarih");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.Property<Guid>("UrunId")
                        .HasColumnType("uuid")
                        .HasColumnName("urun_id");

                    b.HasKey("Id")
                        .HasName("pk_hareketler");

                    b.HasIndex("StokPartisiId")
                        .HasDatabaseName("ix_hareketler_stok_partisi_id");

                    b.HasIndex("UrunId", "Tarih")
                        .HasDatabaseName("ix_hareketler_urun_id_tarih");

                    b.ToTable("hareketler", "stok", t =>
                        {
                            t.HasCheckConstraint("ck_hareketler_miktar_pozitif", "miktar > 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Stok.StokPartisi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<decimal>("AlisFiyati")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("alis_fiyati");

                    b.Property<DateTime>("GirisTarihi")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("giris_tarihi");

                    b.Property<int>("Miktar")
                        .HasColumnType("integer")
                        .HasColumnName("miktar");

                    b.Property<string>("PartiNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("parti_no");

                    b.Property<DateOnly>("SonKullanmaTarihi")
                        .HasColumnType("date")
                        .HasColumnName("son_kullanma_tarihi");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<Guid>("UrunId")
                        .HasColumnType("uuid")
                        .HasColumnName("urun_id");

                    b.HasKey("Id")
                        .HasName("pk_partiler");

                    b.HasIndex("SonKullanmaTarihi")
                        .HasDatabaseName("ix_partiler_son_kullanma_tarihi");

                    b.HasIndex("UrunId", "PartiNo", "SonKullanmaTarihi")
                        .IsUnique()
                        .HasDatabaseName("ix_partiler_urun_id_parti_no_son_kullanma_tarihi");

                    b.ToTable("partiler", "stok", t =>
                        {
                            t.HasCheckConstraint("ck_partiler_alis_fiyati_negatif_degil", "alis_fiyati >= 0");

                            t.HasCheckConstraint("ck_partiler_miktar_negatif_degil", "miktar >= 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Sut.KesintiKaydi", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<Guid?>("IlgiliSutKuraliId")
                        .HasColumnType("uuid")
                        .HasColumnName("ilgili_sut_kurali_id");

                    b.Property<string>("ItirazDurumu")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("itiraz_durumu");

                    b.Property<Guid>("KaydedenKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("kaydeden_kullanici_id");

                    b.Property<DateTime>("KayitZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("kayit_zamani");

                    b.Property<Guid?>("ReceteId")
                        .HasColumnType("uuid")
                        .HasColumnName("recete_id");

                    b.Property<string>("SgkGerekcesi")
                        .IsRequired()
                        .HasMaxLength(500)
                        .HasColumnType("character varying(500)")
                        .HasColumnName("sgk_gerekcesi");

                    b.Property<DateOnly>("Tarih")
                        .HasColumnType("date")
                        .HasColumnName("tarih");

                    b.Property<decimal>("Tutar")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("tutar");

                    b.HasKey("Id")
                        .HasName("pk_kesinti_kayitlari");

                    b.HasIndex("IlgiliSutKuraliId")
                        .HasDatabaseName("ix_kesinti_kayitlari_ilgili_sut_kurali_id");

                    b.HasIndex("KaydedenKullaniciId")
                        .HasDatabaseName("ix_kesinti_kayitlari_kaydeden_kullanici_id");

                    b.HasIndex("ReceteId")
                        .HasDatabaseName("ix_kesinti_kayitlari_recete_id");

                    b.HasIndex("Tarih")
                        .HasDatabaseName("ix_kesinti_kayitlari_tarih");

                    b.ToTable("kesinti_kayitlari", "kural", t =>
                        {
                            t.HasCheckConstraint("ck_kesinti_kayitlari_tutar_pozitif", "tutar > 0");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Sut.SutKurali", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Aciklama")
                        .IsRequired()
                        .HasMaxLength(400)
                        .HasColumnType("character varying(400)")
                        .HasColumnName("aciklama");

                    b.Property<DateOnly>("GecerlilikBaslangic")
                        .HasColumnType("date")
                        .HasColumnName("gecerlilik_baslangic");

                    b.Property<DateOnly?>("GecerlilikBitis")
                        .HasColumnType("date")
                        .HasColumnName("gecerlilik_bitis");

                    b.Property<string>("KapsamDegeri")
                        .IsRequired()
                        .HasMaxLength(80)
                        .HasColumnType("character varying(80)")
                        .HasColumnName("kapsam_degeri");

                    b.Property<string>("KapsamTipi")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("kapsam_tipi");

                    b.Property<string>("Kaynak")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("kaynak");

                    b.Property<string>("Kod")
                        .IsRequired()
                        .HasMaxLength(40)
                        .HasColumnType("character varying(40)")
                        .HasColumnName("kod");

                    b.Property<string>("Kosul")
                        .IsRequired()
                        .HasColumnType("jsonb")
                        .HasColumnName("kosul");

                    b.Property<DateTime?>("OnayZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("onay_zamani");

                    b.Property<Guid?>("OnaylayanKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("onaylayan_kullanici_id");

                    b.Property<string>("RiskliGrup")
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("riskli_grup");

                    b.Property<string>("Sonuc")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("sonuc");

                    b.Property<string>("Tip")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tip");

                    b.HasKey("Id")
                        .HasName("pk_sut_kurallari");

                    b.HasIndex("OnaylayanKullaniciId")
                        .HasDatabaseName("ix_sut_kurallari_onaylayan_kullanici_id");

                    b.HasIndex("KapsamTipi", "KapsamDegeri")
                        .HasDatabaseName("ix_sut_kurallari_kapsam_tipi_kapsam_degeri");

                    b.HasIndex("Kod", "GecerlilikBaslangic")
                        .IsUnique()
                        .HasDatabaseName("ix_sut_kurallari_kod_gecerlilik_baslangic");

                    b.ToTable("sut_kurallari", "kural", t =>
                        {
                            t.HasCheckConstraint("ck_sut_kurallari_gecerlilik_araligi", "gecerlilik_bitis IS NULL OR gecerlilik_bitis >= gecerlilik_baslangic");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Sut.Takip.SutDuyurusu", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<DateTime>("AlinmaZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("alinma_zamani");

                    b.Property<string>("AsilMetin")
                        .IsRequired()
                        .HasMaxLength(4000)
                        .HasColumnType("character varying(4000)")
                        .HasColumnName("asil_metin");

                    b.Property<string>("Baslik")
                        .IsRequired()
                        .HasMaxLength(160)
                        .HasColumnType("character varying(160)")
                        .HasColumnName("baslik");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<string>("HataNotu")
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("hata_notu");

                    b.Property<Guid?>("KararVerenKullaniciId")
                        .HasColumnType("uuid")
                        .HasColumnName("karar_veren_kullanici_id");

                    b.Property<DateTime?>("KararZamani")
                        .HasColumnType("timestamp with time zone")
                        .HasColumnName("karar_zamani");

                    b.Property<string>("KaynakNo")
                        .IsRequired()
                        .HasMaxLength(60)
                        .HasColumnType("character varying(60)")
                        .HasColumnName("kaynak_no");

                    b.Property<string>("KimiEtkiler")
                        .IsRequired()
                        .HasMaxLength(600)
                        .HasColumnType("character varying(600)")
                        .HasColumnName("kimi_etkiler");

                    b.Property<Guid>("KuralId")
                        .HasColumnType("uuid")
                        .HasColumnName("kural_id");

                    b.Property<string>("NeDegisti")
                        .IsRequired()
                        .HasMaxLength(600)
                        .HasColumnType("character varying(600)")
                        .HasColumnName("ne_degisti");

                    b.Property<Guid?>("OncekiKuralId")
                        .HasColumnType("uuid")
                        .HasColumnName("onceki_kural_id");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<string>("Tur")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("tur");

                    b.Property<DateOnly>("YayinTarihi")
                        .HasColumnType("date")
                        .HasColumnName("yayin_tarihi");

                    b.Property<DateOnly>("YururlukTarihi")
                        .HasColumnType("date")
                        .HasColumnName("yururluk_tarihi");

                    b.HasKey("Id")
                        .HasName("pk_sut_duyurulari");

                    b.HasIndex("Durum")
                        .HasDatabaseName("ix_sut_duyurulari_durum");

                    b.HasIndex("KararVerenKullaniciId")
                        .HasDatabaseName("ix_sut_duyurulari_karar_veren_kullanici_id");

                    b.HasIndex("KaynakNo")
                        .IsUnique()
                        .HasDatabaseName("ix_sut_duyurulari_kaynak_no");

                    b.HasIndex("KuralId")
                        .IsUnique()
                        .HasDatabaseName("ix_sut_duyurulari_kural_id");

                    b.HasIndex("OncekiKuralId")
                        .HasDatabaseName("ix_sut_duyurulari_onceki_kural_id");

                    b.ToTable("sut_duyurulari", "kural", t =>
                        {
                            t.HasCheckConstraint("ck_sut_duyurulari_karar", "(durum = 'Bekliyor') = (karar_zamani IS NULL)");

                            t.HasCheckConstraint("ck_sut_duyurulari_yururluk", "yururluk_tarihi >= yayin_tarihi");
                        });
                });

            modelBuilder.Entity("Liganta.Core.Urunler.Urun", b =>
                {
                    b.Property<Guid>("Id")
                        .HasColumnType("uuid")
                        .HasColumnName("id");

                    b.Property<string>("Ad")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("character varying(200)")
                        .HasColumnName("ad");

                    b.Property<bool>("Aktif")
                        .HasColumnType("boolean")
                        .HasColumnName("aktif");

                    b.Property<string>("Barkod")
                        .IsRequired()
                        .HasMaxLength(14)
                        .HasColumnType("character varying(14)")
                        .HasColumnName("barkod");

                    b.Property<int>("KdvOrani")
                        .HasColumnType("integer")
                        .HasColumnName("kdv_orani");

                    b.Property<int>("KritikStokSeviyesi")
                        .HasColumnType("integer")
                        .HasColumnName("kritik_stok_seviyesi");

                    b.Property<decimal>("SatisFiyati")
                        .HasPrecision(18, 2)
                        .HasColumnType("numeric(18,2)")
                        .HasColumnName("satis_fiyati");

                    b.Property<uint>("Surum")
                        .IsConcurrencyToken()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("xid")
                        .HasColumnName("xmin");

                    b.Property<string>("tur")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("tur");

                    b.HasKey("Id")
                        .HasName("pk_urunler");

                    b.HasIndex("Ad")
                        .HasDatabaseName("ix_urunler_ad");

                    b.HasIndex("Barkod")
                        .IsUnique()
                        .HasDatabaseName("ix_urunler_barkod");

                    b.ToTable("urunler", "katalog", t =>
                        {
                            t.HasCheckConstraint("ck_urunler_kritik_stok_seviyesi_negatif_degil", "kritik_stok_seviyesi >= 0");

                            t.HasCheckConstraint("ck_urunler_satis_fiyati_negatif_degil", "satis_fiyati >= 0");
                        });

                    b.HasDiscriminator<string>("tur").HasValue("Urun");

                    b.UseTphMappingStrategy();
                });

            modelBuilder.Entity("Liganta.Data.Its.ItsSimulatorKutusu", b =>
                {
                    b.Property<string>("Gtin")
                        .HasMaxLength(14)
                        .HasColumnType("character varying(14)")
                        .HasColumnName("gtin");

                    b.Property<string>("SeriNo")
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("seri_no");

                    b.Property<string>("Durum")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("durum");

                    b.Property<string>("PartiNo")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("character varying(20)")
                        .HasColumnName("parti_no");

                    b.Property<DateOnly>("SonKullanmaTarihi")
                        .HasColumnType("date")
                        .HasColumnName("son_kullanma_tarihi");

                    b.HasKey("Gtin", "SeriNo")
                        .HasName("pk_simulator_kutulari");

                    b.ToTable("simulator_kutulari", "its");
                });

            modelBuilder.Entity("Liganta.Core.Urunler.Ilac", b =>
                {
                    b.HasBaseType("Liganta.Core.Urunler.Urun");

                    b.Property<string>("AtcKodu")
                        .HasMaxLength(7)
                        .HasColumnType("character varying(7)")
                        .HasColumnName("atc_kodu");

                    b.Property<string>("EtkenMadde")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("character varying(300)")
                        .HasColumnName("etken_madde");

                    b.Property<string>("ReceteTuru")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("recete_turu");

                    b.Property<bool>("Receteli")
                        .HasColumnType("boolean")
                        .HasColumnName("receteli");

                    b.ToTable("urunler", "katalog", t =>
                        {
                            t.HasCheckConstraint("ck_urunler_kritik_stok_seviyesi_negatif_degil", "kritik_stok_seviyesi >= 0");

                            t.HasCheckConstraint("ck_urunler_satis_fiyati_negatif_degil", "satis_fiyati >= 0");
                        });

                    b.HasDiscriminator().HasValue("ilac");
                });

            modelBuilder.Entity("Liganta.Core.Urunler.IlacDisiUrun", b =>
                {
                    b.HasBaseType("Liganta.Core.Urunler.Urun");

                    b.Property<string>("Kategori")
                        .IsRequired()
                        .HasMaxLength(30)
                        .HasColumnType("character varying(30)")
                        .HasColumnName("kategori");

                    b.Property<string>("Marka")
                        .HasMaxLength(100)
                        .HasColumnType("character varying(100)")
                        .HasColumnName("marka");

                    b.ToTable("urunler", "katalog", t =>
                        {
                            t.HasCheckConstraint("ck_urunler_kritik_stok_seviyesi_negatif_degil", "kritik_stok_seviyesi >= 0");

                            t.HasCheckConstraint("ck_urunler_satis_fiyati_negatif_degil", "satis_fiyati >= 0");
                        });

                    b.HasDiscriminator().HasValue("ilac_disi");
                });

            modelBuilder.Entity("Liganta.Core.Cariler.CariHareket", b =>
                {
                    b.HasOne("Liganta.Core.Cariler.CariHesap", null)
                        .WithMany()
                        .HasForeignKey("CariHesapId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_hareketler_cari_hesaplar_cari_hesap_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_hareketler_kullanicilar_kullanici_id");

                    b.HasOne("Liganta.Core.Satislar.Satis", null)
                        .WithMany()
                        .HasForeignKey("SatisId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_hareketler_satislar_satis_id");
                });

            modelBuilder.Entity("Liganta.Core.Cariler.CariHesap", b =>
                {
                    b.HasOne("Liganta.Core.Hastalar.Hasta", null)
                        .WithMany()
                        .HasForeignKey("HastaId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_hesaplar_hastalar_hasta_id");
                });

            modelBuilder.Entity("Liganta.Core.Hastalar.KronikIlac", b =>
                {
                    b.HasOne("Liganta.Core.Hastalar.Hasta", null)
                        .WithMany()
                        .HasForeignKey("HastaId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_kronik_ilaclar_hastalar_hasta_id");

                    b.HasOne("Liganta.Core.Urunler.Urun", null)
                        .WithMany()
                        .HasForeignKey("UrunId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_kronik_ilaclar_urunler_urun_id");
                });

            modelBuilder.Entity("Liganta.Core.Its.BozukKarekod", b =>
                {
                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_bozuk_karekodlar_kullanicilar_kullanici_id");

                    b.HasOne("Liganta.Core.Urunler.Urun", null)
                        .WithMany()
                        .HasForeignKey("UrunId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_bozuk_karekodlar_urunler_urun_id");
                });

            modelBuilder.Entity("Liganta.Core.Its.Deaktivasyon", b =>
                {
                    b.HasOne("Liganta.Core.Stok.KarekodKutu", null)
                        .WithMany()
                        .HasForeignKey("KarekodKutuId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_deaktivasyonlar_karekod_kutulari_karekod_kutu_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_deaktivasyonlar_kullanicilar_kullanici_id");
                });

            modelBuilder.Entity("Liganta.Core.Its.ItsBildirimi", b =>
                {
                    b.HasOne("Liganta.Core.Stok.KarekodKutu", null)
                        .WithMany()
                        .HasForeignKey("KarekodKutuId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_bildirimler_karekod_kutulari_karekod_kutu_id");
                });

            modelBuilder.Entity("Liganta.Core.Kasalar.KasaHareketi", b =>
                {
                    b.HasOne("Liganta.Core.Cariler.CariHesap", null)
                        .WithMany()
                        .HasForeignKey("CariHesapId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_kasa_hareketleri_hesaplar_cari_hesap_id");

                    b.HasOne("Liganta.Core.Kasalar.KasaOturumu", null)
                        .WithMany("Hareketler")
                        .HasForeignKey("KasaOturumuId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_kasa_hareketleri_kasa_oturumlari_kasa_oturumu_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_kasa_hareketleri_kullanicilar_kullanici_id");

                    b.HasOne("Liganta.Core.Satislar.Satis", null)
                        .WithMany()
                        .HasForeignKey("SatisId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_kasa_hareketleri_satislar_satis_id");
                });

            modelBuilder.Entity("Liganta.Core.Kasalar.KasaOturumu", b =>
                {
                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("AcanKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_kasa_oturumlari_kullanicilar_acan_kullanici_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KapatanKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_kasa_oturumlari_kullanicilar_kapatan_kullanici_id");
                });

            modelBuilder.Entity("Liganta.Core.Receteler.EslenenKutu", b =>
                {
                    b.HasOne("Liganta.Core.Stok.KarekodKutu", null)
                        .WithMany()
                        .HasForeignKey("KarekodKutuId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_eslenen_kutular_karekod_kutulari_karekod_kutu_id");

                    b.HasOne("Liganta.Core.Receteler.ReceteKalemi", null)
                        .WithMany("Kutular")
                        .HasForeignKey("ReceteKalemiId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_eslenen_kutular_recete_kalemleri_recete_kalemi_id");

                    b.HasOne("Liganta.Core.Urunler.Urun", null)
                        .WithMany()
                        .HasForeignKey("UrunId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_eslenen_kutular_urunler_urun_id");
                });

            modelBuilder.Entity("Liganta.Core.Receteler.Rapor", b =>
                {
                    b.HasOne("Liganta.Core.Hastalar.Hasta", null)
                        .WithMany()
                        .HasForeignKey("HastaId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_raporlar_hastalar_hasta_id");
                });

            modelBuilder.Entity("Liganta.Core.Receteler.Recete", b =>
                {
                    b.HasOne("Liganta.Core.Hastalar.Hasta", null)
                        .WithMany()
                        .HasForeignKey("HastaId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_receteler_hastalar_hasta_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KaydedenKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_receteler_kullanicilar_kaydeden_kullanici_id");

                    b.HasOne("Liganta.Core.Satislar.Satis", null)
                        .WithMany()
                        .HasForeignKey("SatisId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_receteler_satislar_satis_id");
                });

            modelBuilder.Entity("Liganta.Core.Receteler.ReceteKalemi", b =>
                {
                    b.HasOne("Liganta.Core.Receteler.Rapor", null)
                        .WithMany()
                        .HasForeignKey("RaporId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_recete_kalemleri_raporlar_rapor_id");

                    b.HasOne("Liganta.Core.Receteler.Recete", null)
                        .WithMany("Kalemler")
                        .HasForeignKey("ReceteId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_recete_kalemleri_receteler_recete_id");
                });

            modelBuilder.Entity("Liganta.Core.Satislar.Odeme", b =>
                {
                    b.HasOne("Liganta.Core.Satislar.Satis", null)
                        .WithMany("Odemeler")
                        .HasForeignKey("SatisId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_odemeler_satislar_satis_id");
                });

            modelBuilder.Entity("Liganta.Core.Satislar.Satis", b =>
                {
                    b.HasOne("Liganta.Core.Hastalar.Hasta", null)
                        .WithMany()
                        .HasForeignKey("HastaId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_satislar_hastalar_hasta_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_satislar_kullanicilar_kullanici_id");
                });

            modelBuilder.Entity("Liganta.Core.Satislar.SatisKalemi", b =>
                {
                    b.HasOne("Liganta.Core.Stok.KarekodKutu", null)
                        .WithMany()
                        .HasForeignKey("KarekodKutuId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_satis_kalemleri_karekod_kutulari_karekod_kutu_id");

                    b.HasOne("Liganta.Core.Satislar.Satis", null)
                        .WithMany("Kalemler")
                        .HasForeignKey("SatisId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_satis_kalemleri_satislar_satis_id");

                    b.HasOne("Liganta.Core.Urunler.Urun", null)
                        .WithMany()
                        .HasForeignKey("UrunId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_satis_kalemleri_urunler_urun_id");
                });

            modelBuilder.Entity("Liganta.Core.Sms.SmsMesaji", b =>
                {
                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("GonderenKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_sms_kuyrugu_kullanicilar_gonderen_kullanici_id");

                    b.HasOne("Liganta.Core.Hastalar.Hasta", null)
                        .WithMany()
                        .HasForeignKey("HastaId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_sms_kuyrugu_hastalar_hasta_id");
                });

            modelBuilder.Entity("Liganta.Core.Stok.KarekodKutu", b =>
                {
                    b.HasOne("Liganta.Core.Stok.StokPartisi", null)
                        .WithMany()
                        .HasForeignKey("StokPartisiId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_karekod_kutulari_stok_partileri_stok_partisi_id");
                });

            modelBuilder.Entity("Liganta.Core.Stok.StokHareketi", b =>
                {
                    b.HasOne("Liganta.Core.Stok.StokPartisi", null)
                        .WithMany()
                        .HasForeignKey("StokPartisiId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_hareketler_stok_partileri_stok_partisi_id");

                    b.HasOne("Liganta.Core.Urunler.Urun", null)
                        .WithMany()
                        .HasForeignKey("UrunId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_hareketler_urunler_urun_id");
                });

            modelBuilder.Entity("Liganta.Core.Stok.StokPartisi", b =>
                {
                    b.HasOne("Liganta.Core.Urunler.Urun", null)
                        .WithMany()
                        .HasForeignKey("UrunId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_partiler_urunler_urun_id");
                });

            modelBuilder.Entity("Liganta.Core.Sut.KesintiKaydi", b =>
                {
                    b.HasOne("Liganta.Core.Sut.SutKurali", null)
                        .WithMany()
                        .HasForeignKey("IlgiliSutKuraliId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_kesinti_kayitlari_sut_kurallari_ilgili_sut_kurali_id");

                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KaydedenKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_kesinti_kayitlari_kullanicilar_kaydeden_kullanici_id");

                    b.HasOne("Liganta.Core.Receteler.Recete", null)
                        .WithMany()
                        .HasForeignKey("ReceteId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_kesinti_kayitlari_receteler_recete_id");
                });

            modelBuilder.Entity("Liganta.Core.Sut.SutKurali", b =>
                {
                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("OnaylayanKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_sut_kurallari_kullanicilar_onaylayan_kullanici_id");
                });

            modelBuilder.Entity("Liganta.Core.Sut.Takip.SutDuyurusu", b =>
                {
                    b.HasOne("Liganta.Core.Kimlik.Kullanici", null)
                        .WithMany()
                        .HasForeignKey("KararVerenKullaniciId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_sut_duyurulari_kullanicilar_karar_veren_kullanici_id");

                    b.HasOne("Liganta.Core.Sut.SutKurali", null)
                        .WithMany()
                        .HasForeignKey("KuralId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired()
                        .HasConstraintName("fk_sut_duyurulari_sut_kurallari_kural_id");

                    b.HasOne("Liganta.Core.Sut.SutKurali", null)
                        .WithMany()
                        .HasForeignKey("OncekiKuralId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_sut_duyurulari_sut_kurallari_onceki_kural_id");
                });

            modelBuilder.Entity("Liganta.Core.Kasalar.KasaOturumu", b =>
                {
                    b.Navigation("Hareketler");
                });

            modelBuilder.Entity("Liganta.Core.Receteler.Recete", b =>
                {
                    b.Navigation("Kalemler");
                });

            modelBuilder.Entity("Liganta.Core.Receteler.ReceteKalemi", b =>
                {
                    b.Navigation("Kutular");
                });

            modelBuilder.Entity("Liganta.Core.Satislar.Satis", b =>
                {
                    b.Navigation("Kalemler");

                    b.Navigation("Odemeler");
                });
#pragma warning restore 612, 618
        }
    }
}
