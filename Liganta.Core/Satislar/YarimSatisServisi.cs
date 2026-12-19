using Liganta.Core.Arayuzler;
using Liganta.Core.Denetim;
using Liganta.Core.Kalicilik;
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
        var satisNolari = new List<string>();
        var atlananlar = new List<string>();
        var acikSatislar = await _satislar.AcikSatislariGetirAsync(null, iptal);
        foreach (var satis in acikSatislar.Where(s => s.HareketsizMi(simdi) && s.AyrilmisKutusuVarMi).ToList())
        {
            var birakilan = await SatisinKutulariniBirakAsync(satis, simdi, iptal);
            if (birakilan is null)
            {
                atlananlar.Add(satis.SatisNo);
                continue;
            }
            hareketsizden += birakilan.Value;
            if (birakilan > 0)
            {
                satisNolari.Add(satis.SatisNo);
            }
        }

        var sahipsiz = await _askidakiKutular.SahipsizAyrilmisKutulariBirakAsync(simdi - YarimSatisKurallari.SahipsizKutuBeklemePayi, simdi, iptal);
        var sonuc = new AskidakiKutuSonucu(hareketsizden, sahipsiz, satisNolari) { AtlananSatisNolari = atlananlar };
        if (sonuc.KutuBirakildiMi)
        {
            await _denetim.KullaniciAdinaKaydetAsync(DenetimIslemi.AskidakiKutularBirakildi, null, SistemKullaniciAdi, sonuc.Aciklama(), iptal);
        }
        return sonuc;
    }

    private async Task<int?> SatisinKutulariniBirakAsync(Satis satis, DateTime simdi, CancellationToken iptal)
    {
        var kutuIdleri = new List<Guid>();
        foreach (var kalem in satis.Kalemler.Where(k => k.KutuAyrildi).ToList())
        {
            kutuIdleri.Add(kalem.KarekodKutuId!.Value);
            satis.KutuAyriminiIsaretle(kalem.Id, false);
        }
        await _satislar.GuncelleAsync(satis, iptal);
        try
        {
            await _satislar.KaydetAsync(iptal);
        }
        catch (EszamanlilikHatasi)
        {
            return null;
        }

        var birakilan = 0;
        foreach (var kutuId in kutuIdleri)
        {
            if (await _kutular.AyirmayiBirakAsync(kutuId, simdi, iptal))
            {
                birakilan++;
            }
        }
        return birakilan;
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
