using System.Security.Cryptography;
using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;
using Liganta.Core.Urunler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Karekod;

public sealed class DemoKarekodServisi : IDemoKarekodServisi
{
    private const string Karakterler = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int SeriNoUzunlugu = 14;
    private const int PartiNoUzunlugu = 7;
    private const int MiatAy = 24;
    private const decimal AlisOrani = 0.78m;

    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IYetkiDenetleyici _yetki;
    private readonly TimeProvider _saat;

    public DemoKarekodServisi(IUrunRepository urunler, IStokRepository stok, IYetkiDenetleyici yetki, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(yetki);
        ArgumentNullException.ThrowIfNull(saat);
        _urunler = urunler;
        _stok = stok;
        _yetki = yetki;
        _saat = saat;
    }

    public static string KarekodYaz(Barkod barkod, DateOnly sonKullanmaTarihi, string partiNo, string seriNo)
    {
        ArgumentNullException.ThrowIfNull(barkod);
        return $"01{barkod.Gtin14}17{sonKullanmaTarihi:yyMMdd}10{partiNo}<GS>21{seriNo}";
    }

    public async Task<string?> SatisIcinOnerAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.Satis);
        var bugun = TurkiyeSaati.Bugun(_saat);
        var miktarlar = await _stok.UrunlerinToplamMiktarlariniGetirAsync(iptal);
        var adaylar = (await IlaclariGetirAsync(iptal))
            .Where(i => !i.ReceteGerekir && miktarlar.GetValueOrDefault(i.Id) > 0)
            .ToArray();
        Random.Shared.Shuffle(adaylar);
        foreach (var ilac in adaylar)
        {
            foreach (var parti in await _stok.UrununPartileriniGetirAsync(ilac.Id, true, iptal))
            {
                var kutu = (await _stok.PartininKutulariniGetirAsync(parti.Id, iptal))
                    .FirstOrDefault(k => k.StoktaMi && k.SonKullanmaTarihi >= bugun);
                if (kutu is not null)
                {
                    return KarekodYaz(ilac.Barkod, kutu.SonKullanmaTarihi, kutu.PartiNo, kutu.SeriNo);
                }
            }
        }
        return null;
    }

    public async Task<DemoKutu?> MalKabulIcinUretAsync(CancellationToken iptal = default)
    {
        _yetki.Gerektir(Yetki.MalKabul);
        var ilaclar = await IlaclariGetirAsync(iptal);
        if (ilaclar.Count == 0)
        {
            return null;
        }
        var ilac = ilaclar[Random.Shared.Next(ilaclar.Count)];
        var ay = TurkiyeSaati.Bugun(_saat).AddMonths(MiatAy);
        var miat = new DateOnly(ay.Year, ay.Month, DateTime.DaysInMonth(ay.Year, ay.Month));
        var karekod = KarekodYaz(ilac.Barkod, miat, RastgeleMetin(PartiNoUzunlugu), RastgeleMetin(SeriNoUzunlugu));
        return new DemoKutu(karekod, Math.Max(0.01m, Para.Kurusa(ilac.SatisFiyati * AlisOrani)));
    }

    private static string RastgeleMetin(int uzunluk) => RandomNumberGenerator.GetString(Karakterler, uzunluk);

    private async Task<IReadOnlyList<Ilac>> IlaclariGetirAsync(CancellationToken iptal) =>
        (await _urunler.ListeleAsync(true, iptal)).OfType<Ilac>().Where(i => i.SatisFiyati > 0).ToList();
}
