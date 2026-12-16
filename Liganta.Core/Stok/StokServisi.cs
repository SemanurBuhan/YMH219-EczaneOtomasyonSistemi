using Liganta.Core.Arayuzler;
using Liganta.Core.Karekod;
using Liganta.Core.Stok.Hatalar;

namespace Liganta.Core.Stok;

public sealed class StokServisi
{
    private readonly IUrunRepository _urunler;
    private readonly IStokRepository _stok;
    private readonly IKarekodCozucu _cozucu;
    private readonly TimeProvider _saat;

    public StokServisi(IUrunRepository urunler, IStokRepository stok, IKarekodCozucu cozucu, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(urunler);
        ArgumentNullException.ThrowIfNull(stok);
        ArgumentNullException.ThrowIfNull(cozucu);
        ArgumentNullException.ThrowIfNull(saat);
        _urunler = urunler;
        _stok = stok;
        _cozucu = cozucu;
        _saat = saat;
    }

    private DateTime Simdi => _saat.GetLocalNow().DateTime;

    public async Task<StokGirisSonucu> KarekodlaGirisYapAsync(string hamKarekod, decimal alisFiyati, CancellationToken iptal = default)
    {
        if (alisFiyati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(alisFiyati), alisFiyati, "Alış fiyatı negatif olamaz.");
        }

        var bilgi = _cozucu.Coz(hamKarekod);
        var urun = await _urunler.GtinIleBulAsync(bilgi.Gtin, iptal)
            ?? throw new UrunBulunamadiHatasi(bilgi.Gtin.Deger);

        var simdi = Simdi;
        var bugun = DateOnly.FromDateTime(simdi);
        if (bilgi.MiadiDolmusMu(bugun))
        {
            throw new MiadiGecmisUrunHatasi(bilgi.SonKullanmaTarihi, urun.Ad);
        }

        var mevcutKutu = await _stok.KutuBulAsync(bilgi.Gtin, bilgi.SeriNo, iptal);
        if (mevcutKutu is not null)
        {
            if (mevcutKutu.StoktaMi)
            {
                throw new KarekodTekrarHatasi(bilgi.Gtin.Gtin14, bilgi.SeriNo);
            }
            throw new InvalidOperationException(
                $"{bilgi.Gtin.Gtin14} / {bilgi.SeriNo} karekodlu kutu daha önce {mevcutKutu.Durum} olarak kaydedildi; müşteri iadesi satış iadesinden yapılır.");
        }

        var parti = await _stok.PartiBulAsync(urun.Id, bilgi.PartiNo, bilgi.SonKullanmaTarihi, iptal);
        var yeniParti = parti is null;
        if (parti is null)
        {
            parti = new StokPartisi(urun.Id, bilgi.PartiNo, bilgi.SonKullanmaTarihi, 1, alisFiyati, simdi);
            await _stok.PartiEkleAsync(parti, iptal);
        }
        else
        {
            parti.Ekle(1);
            await _stok.PartiGuncelleAsync(parti, iptal);
        }

        var kutu = new KarekodKutu(bilgi.Gtin, bilgi.SeriNo, bilgi.PartiNo, bilgi.SonKullanmaTarihi, parti.Id);
        await _stok.KutuEkleAsync(kutu, iptal);

        var hareket = new StokHareketi(urun.Id, parti.Id, StokHareketTuru.Giris, 1, simdi, $"Karekod {bilgi.Gtin.Gtin14} / {bilgi.SeriNo}");
        await _stok.HareketEkleAsync(hareket, iptal);

        await _stok.KaydetAsync(iptal);

        return new StokGirisSonucu(
            urun.Id,
            urun.Ad,
            parti.Id,
            kutu.Id,
            parti.PartiNo,
            parti.SonKullanmaTarihi,
            yeniParti,
            parti.Miktar);
    }
}
