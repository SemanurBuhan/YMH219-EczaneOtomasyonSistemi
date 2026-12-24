using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ItsVeKarekod;

public sealed record DeaktivasyonTabloSatiri(string Urun, string SeriNo, string Parti, string Miat, string Neden, string Aciklama, string Zaman, string Yapan, string Its);

public sealed class DeaktivasyonBolumu : TabloBolumu<DeaktivasyonTabloSatiri>
{
    private readonly IDeaktivasyonServisi _servis;

    public DeaktivasyonBolumu(TemaYoneticisi tema, IDeaktivasyonServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
        : this(tema, servis, kilit, isler, new SimpleButton { Text = "Kutu deaktive et" })
    {
    }

    private DeaktivasyonBolumu(TemaYoneticisi tema, IDeaktivasyonServisi servis, SemaphoreSlim kilit, IsTakipcisi isler, SimpleButton ekle)
        : base(tema, kilit, isler, "Deaktivasyon listesi", string.Empty,
        [
            new(nameof(DeaktivasyonTabloSatiri.Urun), "Ürün", 220, 120),
            new(nameof(DeaktivasyonTabloSatiri.SeriNo), "Seri no", 130, 110),
            new(nameof(DeaktivasyonTabloSatiri.Parti), "Parti", 80, 70),
            new(nameof(DeaktivasyonTabloSatiri.Miat), "Miat", 70, 70),
            new(nameof(DeaktivasyonTabloSatiri.Neden), "Neden", 130, 90),
            new(nameof(DeaktivasyonTabloSatiri.Aciklama), "Açıklama", 200, 110),
            new(nameof(DeaktivasyonTabloSatiri.Zaman), "Zaman", 120, 90),
            new(nameof(DeaktivasyonTabloSatiri.Yapan), "Yapan", 120, 90),
            new(nameof(DeaktivasyonTabloSatiri.Its), "İTS bildirimi", 110, 80)
        ], ekle)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        ekle.Click += (_, _) => PencereAc(tema, isler);
        Aciklama = "Miadı geçen, kırılan ya da kaybolan kutular burada kapatılır: stoktan düşer, İTS'ye bildirilir ve bir daha satılamaz.";
    }

    protected override async Task YukleAsync()
    {
        var satirlar = await KilitliAsync(() => _servis.ListeleAsync(Iptal));
        if (!IsDisposed)
        {
            SatirlariGoster(satirlar.Select(s => new DeaktivasyonTabloSatiri(
                s.UrunAdi, s.SeriNo, s.PartiNo, SktMetni(s.SonKullanmaTarihi), Deaktivasyon.NedenAdi(s.Neden), s.Aciklama ?? string.Empty,
                ZamanMetni(s.Zaman), s.KullaniciAdi, BildirimMetni(s.BildirimDurumu))).ToList(), "Deaktive edilmiş kutu yok.");
        }
    }

    private void PencereAc(TemaYoneticisi tema, IsTakipcisi isler)
    {
        using var pencere = new DeaktivasyonPenceresi(
            tema,
            isler,
            metin => KilitliAsync(() => _servis.KutuBulAsync(metin, Iptal)),
            (kutu, neden, aciklama) => KilitliAsync(async () =>
            {
                await _servis.DeaktiveEtAsync(kutu, neden, aciklama, Iptal);
                return true;
            }));
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        Calistir(async () =>
        {
            await YukleAsync();
            MesajGoster("Kutu deaktive edildi ve stoktan düşüldü. İTS bildirimi sıraya alındı.", DurumRengi.Uygun);
        }, "deaktivasyon-yenile");
    }

    private static string BildirimMetni(ItsBildirimDurumu? durum) => durum switch
    {
        ItsBildirimDurumu.Gonderildi => "Bildirildi",
        ItsBildirimDurumu.Bekliyor => "Sırada",
        null => "Yok",
        _ => "Reddedildi"
    };
}
