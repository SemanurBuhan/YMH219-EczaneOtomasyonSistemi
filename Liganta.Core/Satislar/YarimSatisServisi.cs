using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kimlik;
using Liganta.Core.Zaman;

namespace Liganta.Core.Satislar;

public sealed class YarimSatisServisi : IYarimSatisServisi
{
    public const string SistemKullaniciAdi = "sistem";

    private readonly ISatisRepository _satislar;
    private readonly IKarekodKutuRepository _kutular;
    private readonly IAskidakiKutuRepository _askidakiKutular;
    private readonly IOturum _oturum;
    private readonly TimeProvider _saat;
    private readonly IDenetimKaydedici _denetim;

    public YarimSatisServisi(
        ISatisRepository satislar,
        IKarekodKutuRepository kutular,
        IAskidakiKutuRepository askidakiKutular,
        IOturum oturum,
        TimeProvider saat,
        IDenetimKaydedici denetim)
    {
        ArgumentNullException.ThrowIfNull(satislar);
        ArgumentNullException.ThrowIfNull(kutular);
        ArgumentNullException.ThrowIfNull(askidakiKutular);
        ArgumentNullException.ThrowIfNull(oturum);
        ArgumentNullException.ThrowIfNull(saat);
        ArgumentNullException.ThrowIfNull(denetim);
        _satislar = satislar;
        _kutular = kutular;
        _askidakiKutular = askidakiKutular;
        _oturum = oturum;
        _saat = saat;
        _denetim = denetim;
    }

    public async Task<AskidakiKutuSonucu> AskidakiKutulariBirakAsync(CancellationToken iptal = default)
    {
        var simdi = TurkiyeSaati.SimdiUtc(_saat);
        var hareketsizden = 0;
        var guncellendi = false;
        var satisNolari = new List<string>();
        var acikSatislar = await _satislar.AcikSatislariGetirAsync(null, iptal);
        foreach (var satis in acikSatislar.Where(s => s.HareketsizMi(simdi) && s.AyrilmisKutusuVarMi))
        {
            var birakilan = 0;
            foreach (var kalem in satis.Kalemler.Where(k => k.KutuAyrildi).ToList())
            {
                if (await _kutular.AyirmayiBirakAsync(kalem.KarekodKutuId!.Value, simdi, iptal))
                {
                    birakilan++;
                }
                satis.KutuAyriminiIsaretle(kalem.Id, false);
            }
            await _satislar.GuncelleAsync(satis, iptal);
            guncellendi = true;
            hareketsizden += birakilan;
            if (birakilan > 0)
            {
                satisNolari.Add(satis.SatisNo);
            }
        }
        if (guncellendi)
        {
            await _satislar.KaydetAsync(iptal);
        }

        var sahipsiz = await _askidakiKutular.SahipsizAyrilmisKutulariBirakAsync(simdi - YarimSatisKurallari.SahipsizKutuBeklemePayi, simdi, iptal);
        var sonuc = new AskidakiKutuSonucu(hareketsizden, sahipsiz, satisNolari);
        if (sonuc.KutuBirakildiMi)
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.AskidakiKutularBirakildi, null, SistemKullaniciAdi, sonuc.Aciklama(), iptal);
        }
        return sonuc;
    }

    public async Task<IReadOnlyList<YarimKalanSatis>> YarimKalanSatislariGetirAsync(CancellationToken iptal = default)
    {
        if (!_oturum.AcikMi || _oturum.KullaniciId is not { } kullaniciId || !_oturum.YetkisiVarMi(Yetki.Satis))
        {
            return [];
        }
        Guid? filtre = _oturum.Rol == Rol.Eczaci ? null : kullaniciId;
        var satislar = await _satislar.AcikSatislariGetirAsync(filtre, iptal);
        return satislar
            .Where(s => s.YarimKaldiMi && (filtre is null || s.KullaniciId == kullaniciId))
            .OrderBy(s => s.SonIslemZamani)
            .Select(YarimKalanSatis.Olustur)
            .ToList();
    }
}
