using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Raporlar;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Raporlar;

public sealed record GunlukSatisSatiri(GunlukSatisOzeti Ozet, string Gun)
{
    public int Satis => Ozet.SatisSayisi;

    public int Receteli => Ozet.ReceteliSayisi;

    public decimal Nakit => Ozet.Nakit;

    public decimal Kart => Ozet.Kart;

    public decimal Veresiye => Ozet.Veresiye;

    public decimal Kurum => Ozet.Kurum;

    public decimal Toplam => Ozet.Toplam;

    public decimal Ortalama => Ozet.Ortalama;
}

public sealed class GunlukSatisBolumu : TabloBolumu<GunlukSatisSatiri>
{
    private readonly IRaporServisi _servis;
    private readonly ComboBoxEdit _donem;

    public GunlukSatisBolumu(TemaYoneticisi tema, IRaporServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
        : this(tema, servis, kilit, isler, RaporDonemi.SecimOlustur())
    {
    }

    private GunlukSatisBolumu(TemaYoneticisi tema, IRaporServisi servis, SemaphoreSlim kilit, IsTakipcisi isler, ComboBoxEdit donem)
        : base(tema, kilit, isler, "Günlük satış özeti", string.Empty,
        [
            new(nameof(GunlukSatisSatiri.Gun), "Gün", 170, 100),
            new(nameof(GunlukSatisSatiri.Satis), "Satış", 60, 50),
            new(nameof(GunlukSatisSatiri.Receteli), "Reçeteli", 70, 60),
            new(nameof(GunlukSatisSatiri.Toplam), "Toplam", 110, 80, Para.SutunBicimi),
            new(nameof(GunlukSatisSatiri.Nakit), "Nakit", 110, 80, Para.SutunBicimi),
            new(nameof(GunlukSatisSatiri.Kart), "Kart", 110, 80, Para.SutunBicimi),
            new(nameof(GunlukSatisSatiri.Veresiye), "Veresiye", 110, 80, Para.SutunBicimi),
            new(nameof(GunlukSatisSatiri.Kurum), "Kurum", 110, 80, Para.SutunBicimi),
            new(nameof(GunlukSatisSatiri.Ortalama), "Satış başı", 100, 80, Para.SutunBicimi)
        ], donem)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        _donem = donem;
        donem.SelectedIndexChanged += (_, _) => Calistir(YukleAsync, "yukle");
        Aciklama = "Tamamlanan satışların gün gün toplamı. Yarım kalan ve iptal edilen satışlar sayılmaz.";
    }

    protected override async Task YukleAsync()
    {
        var gun = RaporDonemi.Gun(_donem);
        var ozetler = await KilitliAsync(() => _servis.GunlukSatislariGetirAsync(gun, Iptal));
        if (IsDisposed)
        {
            return;
        }
        SatirlariGoster(ozetler.Select(o => new GunlukSatisSatiri(o, o.Gun.ToString("d MMM yyyy ddd", Turkce))).ToList(), "Satış yok.");
        var sayi = ozetler.Sum(o => o.SatisSayisi);
        MesajGoster(sayi == 0
            ? $"{RaporDonemi.Metin(gun)}: satış yok."
            : $"{RaporDonemi.Metin(gun)}: {sayi.ToString("N0", Turkce)} satış, toplam {Para.Metin(ozetler.Sum(o => o.Toplam))}.", DurumRengi.Bilgi);
    }
}
