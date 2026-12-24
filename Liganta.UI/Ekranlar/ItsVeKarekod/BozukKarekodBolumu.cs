using DevExpress.XtraEditors;
using Liganta.Core.Arayuzler;
using Liganta.Core.Isler;
using Liganta.Core.Its;
using Liganta.UI.Ekranlar.SutTakibi;
using Liganta.UI.Ortak;
using Liganta.UI.Tema;

namespace Liganta.UI.Ekranlar.ItsVeKarekod;

public sealed record BozukKarekodTabloSatiri(BozukKarekodSatiri Kayit, string Zaman)
{
    public string Urun => Kayit.UrunAdi;

    public string Sorun => BozukKarekod.SorunAdi(Kayit.Sorun);

    public string Depo => Kayit.DepoAdi ?? string.Empty;

    public string Not => Kayit.Not ?? string.Empty;

    public string Durum => BozukKarekod.DurumAdi(Kayit.Durum);

    public string Yapan => Kayit.KullaniciAdi;

    public string Islem => Kayit.Durum switch
    {
        BozukKarekodDurumu.Bekliyor => "Depoya bildirdim",
        BozukKarekodDurumu.DepoyaBildirildi => "Çözüldü",
        _ => string.Empty
    };
}

public sealed class BozukKarekodBolumu : TabloBolumu<BozukKarekodTabloSatiri>
{
    private readonly IBozukKarekodServisi _servis;

    public BozukKarekodBolumu(TemaYoneticisi tema, IBozukKarekodServisi servis, SemaphoreSlim kilit, IsTakipcisi isler)
        : this(tema, servis, kilit, isler, new SimpleButton { Text = "Bozuk karekod ekle" })
    {
    }

    private BozukKarekodBolumu(TemaYoneticisi tema, IBozukKarekodServisi servis, SemaphoreSlim kilit, IsTakipcisi isler, SimpleButton ekle)
        : base(tema, kilit, isler, "Bozuk karekod listesi", nameof(BozukKarekodTabloSatiri.Islem),
        [
            new(nameof(BozukKarekodTabloSatiri.Urun), "Ürün", 220, 120),
            new(nameof(BozukKarekodTabloSatiri.Sorun), "Sorun", 160, 100),
            new(nameof(BozukKarekodTabloSatiri.Depo), "Depo", 130, 90),
            new(nameof(BozukKarekodTabloSatiri.Not), "Not", 200, 110),
            new(nameof(BozukKarekodTabloSatiri.Durum), "Durum", 110, 90),
            new(nameof(BozukKarekodTabloSatiri.Zaman), "Kayıt", 120, 90),
            new(nameof(BozukKarekodTabloSatiri.Yapan), "Yazan", 120, 90),
            new(nameof(BozukKarekodTabloSatiri.Islem), "İşlem", 120, 90)
        ], ekle)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _servis = servis;
        ekle.Click += (_, _) => PencereAc(tema, isler);
        Aciklama = "Karekodu okunmayan ya da bilgisi yanlış gelen kutular burada tutulur. Depoya bildirdikçe ve sorun çözüldükçe durumu ilerletin.";
    }

    protected override async Task YukleAsync()
    {
        var satirlar = await KilitliAsync(() => _servis.ListeleAsync(Iptal));
        if (!IsDisposed)
        {
            SatirlariGoster(satirlar.Select(s => new BozukKarekodTabloSatiri(s, ZamanMetni(s.KayitZamani))).ToList(), "Kayıtlı bozuk karekod yok.");
        }
    }

    protected override void IslemTiklandi(BozukKarekodTabloSatiri satir) => Calistir(async () =>
    {
        await KilitliAsync(async () =>
        {
            await _servis.IlerletAsync(satir.Kayit.Id, satir.Kayit.Durum, Iptal);
            return true;
        });
        await YukleAsync();
        MesajGoster($"{satir.Urun}: durum güncellendi.", DurumRengi.Uygun);
    }, "bozuk-ilerlet");

    private void PencereAc(TemaYoneticisi tema, IsTakipcisi isler)
    {
        using var pencere = new BozukKarekodPenceresi(
            tema,
            isler,
            metin => KilitliAsync(() => _servis.UrunAraAsync(metin, Iptal)),
            girdi => KilitliAsync(async () =>
            {
                await _servis.EkleAsync(girdi, Iptal);
                return true;
            }));
        if (pencere.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        Calistir(async () =>
        {
            await YukleAsync();
            MesajGoster("Bozuk karekod listeye eklendi.", DurumRengi.Uygun);
        }, "bozuk-yenile");
    }
}
