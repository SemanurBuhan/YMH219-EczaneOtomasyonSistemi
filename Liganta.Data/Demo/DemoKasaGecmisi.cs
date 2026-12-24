using Liganta.Core.Kasalar;
using Liganta.Core.Satislar;
using Liganta.Core.Zaman;

namespace Liganta.Data.Demo;

internal static class DemoKasaGecmisi
{
    public const decimal AcilisNakdi = 1000m;

    public const string BankaAciklamasi = "Bankaya yatırıldı";

    public static IEnumerable<KasaOturumu> Olustur(IEnumerable<Satis> satislar, Guid eczaciId)
    {
        ArgumentNullException.ThrowIfNull(satislar);
        foreach (var gun in satislar.GroupBy(s => TurkiyeSaati.Gun(s.Tarih)).OrderBy(g => g.Key))
        {
            var gunBasi = TurkiyeSaati.GunBaslangiciUtc(gun.Key);
            var oturum = new KasaOturumu(AcilisNakdi, eczaciId, gunBasi.AddHours(8.75));
            foreach (var satis in gun.OrderBy(s => s.Tarih))
            {
                foreach (var grup in satis.Odemeler.Where(o => o.OdemeTipi is OdemeTipi.Nakit or OdemeTipi.Kart).GroupBy(o => o.OdemeTipi))
                {
                    oturum.HareketEkle(
                        grup.Key == OdemeTipi.Nakit ? KasaHareketTuru.NakitSatis : KasaHareketTuru.KartSatis,
                        grup.Sum(o => o.Tutar),
                        grup.Max(o => o.Tarih),
                        satis.KullaniciId,
                        $"Satış {satis.SatisNo}",
                        satis.Id);
                }
            }
            if (oturum.NakitSatisToplami > 0)
            {
                oturum.HareketEkle(KasaHareketTuru.ParaCekme, oturum.NakitSatisToplami, gunBasi.AddHours(20.1), eczaciId, BankaAciklamasi);
            }
            oturum.Kapat(oturum.BeklenenNakit, oturum.KartToplami, gunBasi.AddHours(20.25), eczaciId);
            yield return oturum;
        }
    }
}
