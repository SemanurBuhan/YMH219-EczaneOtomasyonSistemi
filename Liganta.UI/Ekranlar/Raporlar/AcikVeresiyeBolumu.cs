using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Urunler;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.Raporlar;

public sealed record AcikVeresiyeSatiri(string Ad, string Tur, decimal Borc, string Limit, string Kalan);

public sealed class AcikVeresiyeBolumu : TabloBolumu<AcikVeresiyeSatiri>
{
    private readonly ICariServisi _cariler;

    public AcikVeresiyeBolumu(TemaYoneticisi tema, ICariServisi cariler, SemaphoreSlim kilit, IsTakipcisi isler)
        : base(tema, kilit, isler, "Açık veresiyeler", string.Empty,
        [
            new(nameof(AcikVeresiyeSatiri.Ad), "Hesap", 280, 130),
            new(nameof(AcikVeresiyeSatiri.Tur), "Tür", 80, 60),
            new(nameof(AcikVeresiyeSatiri.Borc), "Borç", 120, 90, Para.SutunBicimi),
            new(nameof(AcikVeresiyeSatiri.Limit), "Limit", 120, 90, Sagda: true),
            new(nameof(AcikVeresiyeSatiri.Kalan), "Daha yazılabilir", 130, 90, Sagda: true)
        ])
    {
        ArgumentNullException.ThrowIfNull(cariler);
        _cariler = cariler;
        Aciklama = "Borcu olan hesaplar, en yüksek borçtan başlayarak. Tahsilat Hastalar ve veresiye ekranından alınır.";
    }

    protected override async Task YukleAsync()
    {
        var hesaplar = await KilitliAsync(() => _cariler.BorcluHesaplariGetirAsync(Iptal));
        if (IsDisposed)
        {
            return;
        }
        SatirlariGoster(hesaplar.Select(h => new AcikVeresiyeSatiri(
            h.Ad,
            h.TurAdi,
            h.Bakiye,
            h.KrediLimiti is { } limit ? Para.Metin(limit) : "Limitsiz",
            h.KalanLimit is { } kalan ? Para.Metin(Math.Max(0, kalan)) : "Limitsiz")).ToList(), "Açık veresiye yok.");
        MesajGoster(hesaplar.Count == 0 ? string.Empty : $"{hesaplar.Count} hesapta toplam {Para.Metin(hesaplar.Sum(h => h.Bakiye))} borç var.", DurumRengi.Bilgi);
    }
}
