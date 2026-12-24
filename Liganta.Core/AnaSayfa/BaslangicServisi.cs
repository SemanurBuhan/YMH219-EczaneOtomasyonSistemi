using Liganta.Core.Arayuzler;
using Liganta.Core.Kimlik;

namespace Liganta.Core.AnaSayfa;

public sealed class BaslangicServisi : IBaslangicServisi
{
    private readonly IBaslangicDurumuRepository _depo;
    private readonly IYetkiDenetleyici _yetki;

    public BaslangicServisi(IBaslangicDurumuRepository depo, IYetkiDenetleyici yetki)
    {
        ArgumentNullException.ThrowIfNull(depo);
        ArgumentNullException.ThrowIfNull(yetki);
        _depo = depo;
        _yetki = yetki;
    }

    public async Task<IReadOnlyList<BaslangicAdimi>> AdimlariGetirAsync(CancellationToken iptal = default)
    {
        if (!_yetki.YetkisiVarMi(Yetki.StokYukleme) || !_yetki.YetkisiVarMi(Yetki.KullaniciYonetimi))
        {
            return [];
        }
        var durum = await _depo.DurumGetirAsync(iptal);
        if (durum.SatisVar || durum.TamamMi)
        {
            return [];
        }
        return
        [
            new BaslangicAdimi(BaslangicAdimiTuru.StokYukle, durum.StokVar, "Stoğunuzu yükleyin",
                "Ürünlerinizi Excel ya da CSV dosyasından toplu ekleyin. Boş şablonu pencereden indirebilirsiniz.", "Dosyadan yükle"),
            new BaslangicAdimi(BaslangicAdimiTuru.CalisanEkle, durum.CalisanVar, "Çalışanlarınızı ekleyin",
                "Kalfa ve muhasebeci kendi hesabıyla girer; her rol yalnızca kendi işini görür.", "Çalışan ekle"),
            new BaslangicAdimi(BaslangicAdimiTuru.KasaAc, durum.KasaAcildi, "Kasayı açın",
                "Çekmecedeki parayı yazıp günü başlatın. Satışlar kasaya kendiliğinden işlenir.", "Kasayı aç")
        ];
    }
}
