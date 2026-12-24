using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Raporlar;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Raporlar;

public sealed record CokSatanUrunSatiri(int Sira, string Urun, int Adet, decimal Tutar);

public sealed class CokSatanlarBolumu : TabloBolumu<CokSatanUrunSatiri>
{
    private readonly IRaporServisi _servis;
    private readonly ComboBoxEdit _donem;

    public CokSatanlarBolumu(TemaYoneticisi tema, IRaporServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
        : this(tema, servis, kilit, isler, RaporDonemi.SecimOlustur())
    {
    }

    private CokSatanlarBolumu(TemaYoneticisi tema, IRaporServisi servis, SemaphoreSlim kilit, IsTakipcisi isler, ComboBoxEdit donem)
        : base(tema, kilit, isler, "En çok satanlar", string.Empty,
        [
            new(nameof(CokSatanUrunSatiri.Sira), "Sıra", 50, 45),
            new(nameof(CokSatanUrunSatiri.Urun), "Ürün", 420, 160),
            new(nameof(CokSatanUrunSatiri.Adet), "Satılan kutu", 100, 70),
            new(nameof(CokSatanUrunSatiri.Tutar), "Tutar", 130, 90, Para.SutunBicimi)
        ], donem)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        _donem = donem;
        donem.SelectedIndexChanged += (_, _) => Calistir(YukleAsync, "yukle");
        Aciklama = $"Seçilen dönemde en çok satılan {RaporServisi.EnFazlaUrun} ürün.";
    }

    protected override async Task YukleAsync()
    {
        var gun = RaporDonemi.Gun(_donem);
        var urunler = await KilitliAsync(() => _servis.EnCokSatanlariGetirAsync(gun, Iptal));
        if (!IsDisposed)
        {
            SatirlariGoster(urunler.Select((u, i) => new CokSatanUrunSatiri(i + 1, u.UrunAdi, u.Adet, u.Tutar)).ToList(), $"{RaporDonemi.Metin(gun)}: satış yok.");
        }
    }
}
