using Liganta.Core.Arayuzler;
using Liganta.Core.Zaman;

namespace Liganta.Core.Denetim;

public sealed class DenetimKaydedici : IDenetimKaydedici
{
    private readonly IDenetimKaydiRepository _kayitlar;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;

    public DenetimKaydedici(IDenetimKaydiRepository kayitlar, IOturum oturum, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(kayitlar);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        _kayitlar = kayitlar;
        _oturum = oturum;
        _saat = saat;
    }

    public Task KaydetAsync(DenetimIslemi islem, string? aciklama = null, CancellationToken iptal = default)
    {
        var bilgi = _oturum.Bilgi;
        return KullaniciAdinaKaydetAsync(islem, bilgi?.KullaniciId, bilgi?.KullaniciAdi, aciklama, iptal);
    }

    public async Task KullaniciAdinaKaydetAsync(DenetimIslemi islem, Guid? kullaniciId, string? kullaniciAdi, string? aciklama = null, CancellationToken iptal = default)
    {
        var kayit = new DenetimKaydi(
            TurkiyeSaati.SimdiUtc(_saat),
            islem,
            kullaniciId == Guid.Empty ? null : kullaniciId,
            DenetimKaydi.Kisalt(kullaniciAdi, DenetimKaydi.KullaniciAdiEnFazlaUzunluk),
            DenetimKaydi.Kisalt(aciklama, DenetimKaydi.AciklamaEnFazlaUzunluk));
        await _kayitlar.EkleAsync(kayit, iptal);
        await _kayitlar.KaydetAsync(iptal);
    }
}
