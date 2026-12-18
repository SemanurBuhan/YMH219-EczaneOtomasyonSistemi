using Liganta.Core.Denetim;
using Liganta.Data.Repolar;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Tests.Veri;

public class DenetimKaydiRepositoryTestleri : IDisposable
{
    private static readonly DateTime Gun = new(2026, 12, 17, 0, 0, 0);

    private readonly SqliteBaglami _veri = new();

    public void Dispose() => _veri.Dispose();

    private async Task EkleAsync(params DenetimKaydi[] kayitlar)
    {
        await using var baglam = _veri.YeniBaglam();
        var repo = new DenetimKaydiRepository(baglam);
        foreach (var kayit in kayitlar)
        {
            await repo.EkleAsync(kayit);
        }
        await repo.KaydetAsync();
    }

    private async Task<IReadOnlyList<DenetimKaydi>> ListeleAsync(DenetimFiltresi filtre)
    {
        await using var baglam = _veri.YeniBaglam();
        return await new DenetimKaydiRepository(baglam).ListeleAsync(filtre);
    }

    private static DenetimKaydi Kayit(int saat, DenetimIslemi islem = DenetimIslemi.GirisBasarili, string? kullanici = "ayse.yilmaz", string? aciklama = null)
        => new(Gun.AddHours(saat), islem, kullanici is null ? null : Guid.NewGuid(), kullanici, aciklama);

    [Fact]
    public async Task F22_Kayit_Eklenir_Ve_Tum_Alanlariyla_Okunur()
    {
        var kayit = Kayit(9, DenetimIslemi.FiyatOnaylandi, "ayse.yilmaz", "3 fiyat onaylandı");
        await EkleAsync(kayit);

        var sonuc = Assert.Single(await ListeleAsync(DenetimFiltresi.Tumu));

        Assert.Equal(kayit.Id, sonuc.Id);
        Assert.Equal(DenetimIslemi.FiyatOnaylandi, sonuc.Islem);
        Assert.Equal("ayse.yilmaz", sonuc.KullaniciAdi);
        Assert.Equal("3 fiyat onaylandı", sonuc.Aciklama);
        Assert.Equal(Gun.AddHours(9), sonuc.Tarih);
    }

    [Fact]
    public async Task F22_Kayitlar_En_Yeniden_Eskiye_Siralanir()
    {
        await EkleAsync(Kayit(9), Kayit(15), Kayit(12));

        var sonuc = await ListeleAsync(DenetimFiltresi.Tumu);

        Assert.Equal([Gun.AddHours(15), Gun.AddHours(12), Gun.AddHours(9)], sonuc.Select(k => k.Tarih).ToArray());
    }

    [Fact]
    public async Task F22_Islem_Ve_Kullanici_Filtresi_Calisir()
    {
        await EkleAsync(
            Kayit(9, DenetimIslemi.GirisBasarili, "ayse.yilmaz"),
            Kayit(10, DenetimIslemi.GirisBasarisiz, "ayse.yilmaz"),
            Kayit(11, DenetimIslemi.GirisBasarili, "mehmet.kaya"));

        var islemFiltresi = await ListeleAsync(new DenetimFiltresi(islem: DenetimIslemi.GirisBasarisiz));
        var kullaniciFiltresi = await ListeleAsync(new DenetimFiltresi(kullaniciAdi: "MEHMET.KAYA"));
        var ikisi = await ListeleAsync(new DenetimFiltresi(kullaniciAdi: "ayse.yilmaz", islem: DenetimIslemi.GirisBasarili));

        Assert.Single(islemFiltresi);
        Assert.Equal("mehmet.kaya", Assert.Single(kullaniciFiltresi).KullaniciAdi);
        Assert.Equal(Gun.AddHours(9), Assert.Single(ikisi).Tarih);
    }

    [Fact]
    public async Task F22_Bitis_Tarihi_Dahil_Degildir_Baslangic_Dahildir()
    {
        await EkleAsync(Kayit(9), Kayit(10), Kayit(11));

        var sonuc = await ListeleAsync(new DenetimFiltresi(Gun.AddHours(9), Gun.AddHours(11)));

        Assert.Equal([Gun.AddHours(10), Gun.AddHours(9)], sonuc.Select(k => k.Tarih).ToArray());
    }

    [Fact]
    public async Task F22_Gun_Araligi_Son_Gunun_Tamamini_Turkiye_Gunune_Gore_Kapsar()
    {
        var oncekiGunSonu = new DateTime(2026, 12, 16, 20, 59, 0, DateTimeKind.Utc);
        var gunBasi = new DateTime(2026, 12, 16, 21, 0, 0, DateTimeKind.Utc);
        var gunSonu = new DateTime(2026, 12, 17, 20, 59, 0, DateTimeKind.Utc);
        var sonrakiGunBasi = new DateTime(2026, 12, 17, 21, 0, 0, DateTimeKind.Utc);
        await EkleAsync(
            new DenetimKaydi(oncekiGunSonu, DenetimIslemi.Cikis, null, null),
            new DenetimKaydi(gunBasi, DenetimIslemi.Cikis, null, null),
            new DenetimKaydi(gunSonu, DenetimIslemi.Cikis, null, null),
            new DenetimKaydi(sonrakiGunBasi, DenetimIslemi.Cikis, null, null));

        var sonuc = await ListeleAsync(DenetimFiltresi.GunAraligi(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 17)));

        Assert.Equal([gunSonu, gunBasi], sonuc.Select(k => k.Tarih).ToArray());
    }

    [Fact]
    public async Task F22_Birden_Fazla_Gunluk_Aralik_Ilk_Gunun_Basini_Ve_Son_Gunun_Sonunu_Kapsar()
    {
        await EkleAsync(
            new DenetimKaydi(new DateTime(2026, 12, 16, 20, 59, 0, DateTimeKind.Utc), DenetimIslemi.Cikis, null, null),
            new DenetimKaydi(new DateTime(2026, 12, 16, 21, 0, 0, DateTimeKind.Utc), DenetimIslemi.Cikis, null, null),
            new DenetimKaydi(new DateTime(2026, 12, 18, 20, 59, 0, DateTimeKind.Utc), DenetimIslemi.Cikis, null, null),
            new DenetimKaydi(new DateTime(2026, 12, 18, 21, 0, 0, DateTimeKind.Utc), DenetimIslemi.Cikis, null, null));

        var sonuc = await ListeleAsync(DenetimFiltresi.GunAraligi(new DateOnly(2026, 12, 17), new DateOnly(2026, 12, 18)));

        Assert.Equal(2, sonuc.Count);
    }

    [Fact]
    public async Task F22_EnFazla_Siniri_En_Yeni_Kayitlari_Tutar()
    {
        await EkleAsync(Kayit(1), Kayit(2), Kayit(3), Kayit(4), Kayit(5));

        var sonuc = await ListeleAsync(new DenetimFiltresi(enFazla: 2));

        Assert.Equal([Gun.AddHours(5), Gun.AddHours(4)], sonuc.Select(k => k.Tarih).ToArray());
    }

    [Fact]
    public async Task F22_Kullanicisiz_Kayit_Yazilabilir()
    {
        await EkleAsync(Kayit(9, DenetimIslemi.GirisBasarisiz, null, "Bu adla kayıtlı kullanıcı yok."));

        var sonuc = Assert.Single(await ListeleAsync(DenetimFiltresi.Tumu));

        Assert.Null(sonuc.KullaniciId);
        Assert.Null(sonuc.KullaniciAdi);
    }

    [Fact]
    public async Task F22_Kayit_Yokken_Bos_Liste_Doner()
    {
        Assert.Empty(await ListeleAsync(DenetimFiltresi.Tumu));
    }

    [Fact]
    public async Task F22_Gecersiz_Filtreler_Olusmaz()
    {
        Assert.Throws<ArgumentException>(() => new DenetimFiltresi(Gun.AddDays(1), Gun));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DenetimFiltresi(enFazla: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DenetimFiltresi(enFazla: DenetimFiltresi.EnFazlaSiniri + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DenetimFiltresi(islem: (DenetimIslemi)999));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task F22_Uzun_Aciklama_Denetim_Kaydedici_Tarafindan_Kisaltilir_Ve_Kaydedilir()
    {
        await using (var baglam = _veri.YeniBaglam())
        {
            var kaydedici = new DenetimKaydedici(new DenetimKaydiRepository(baglam), new Liganta.Core.Kimlik.OturumYoneticisi(), TimeProvider.System);
            await kaydedici.KaydetAsync(DenetimIslemi.AyarDegistirildi, new string('x', 900));
        }

        var kayit = Assert.Single(await ListeleAsync(DenetimFiltresi.Tumu));
        Assert.Equal(DenetimKaydi.AciklamaEnFazlaUzunluk, kayit.Aciklama!.Length);
        Assert.EndsWith("…", kayit.Aciklama);
    }
}
