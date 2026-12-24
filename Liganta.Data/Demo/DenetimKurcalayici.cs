using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Demo;

public sealed class DenetimKurcalayici : IDenetimKurcalayici
{
    public const string YalnizcaDemoMesaji = "Bu deneme yalnızca örnek verilerle çalışan eczanede yapılır; gerçek kayıtlara dokunulmaz.";

    private const string EklenenMetin = " (sonradan değiştirildi)";

    private readonly LigantaDbContext _baglam;
    private readonly IYetkiDenetleyici _yetki;

    public DenetimKurcalayici(LigantaDbContext baglam, IYetkiDenetleyici yetki)
    {
        ArgumentNullException.ThrowIfNull(baglam);
        ArgumentNullException.ThrowIfNull(yetki);
        _baglam = baglam;
        _yetki = yetki;
    }

    public async Task<string> KurcalaAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.DemoPaneli);
        var kayitlar = _baglam.DenetimKayitlari.AsNoTracking();
        var ilk = await kayitlar.OrderBy(d => d.Sira).FirstOrDefaultAsync(iptal);
        if (ilk is not { Islem: DemoVeriYukleyici.SifirlamaDenetimIslemi })
        {
            throw new InvalidOperationException(YalnizcaDemoMesaji);
        }
        var sayi = await kayitlar.CountAsync(iptal);
        var secilen = await kayitlar.OrderBy(d => d.Sira).Skip(sayi / 2).FirstAsync(iptal);
        var aciklama = DenetimKaydi.Kisalt((secilen.Aciklama ?? secilen.IslemAdi) + EklenenMetin, DenetimKaydi.AciklamaEnFazlaUzunluk);

        await using var islem = await _baglam.Database.BeginTransactionAsync(iptal);
        await _baglam.Database.ExecuteSqlRawAsync("ALTER TABLE kimlik.denetim_kayitlari DISABLE TRIGGER denetim_kaydi_degistirilemez", iptal);
        await _baglam.Database.ExecuteSqlAsync($"UPDATE kimlik.denetim_kayitlari SET aciklama = {aciklama} WHERE id = {secilen.Id}", iptal);
        await _baglam.Database.ExecuteSqlRawAsync("ALTER TABLE kimlik.denetim_kayitlari ENABLE TRIGGER denetim_kaydi_degistirilemez", iptal);
        await islem.CommitAsync(iptal);
        return $"{secilen.Sira}. kaydın açıklaması ({secilen.IslemAdi}) veritabanında gizlice değiştirildi. Raporlar > Kullanıcı işlem kaydı'nda Zinciri doğrula'ya basın; program değişikliği bulur.";
    }
}
