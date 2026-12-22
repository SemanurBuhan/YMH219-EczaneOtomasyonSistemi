using Liganta.Core.Metin;
using Liganta.Core.Receteler;

namespace Liganta.Core.Sut;

public sealed class SutKontrolBaglami
{
    public const int GecmisGunSayisi = 90;

    public SutKontrolBaglami(
        Recete recete,
        IEnumerable<Rapor>? raporlar = null,
        IEnumerable<GecmisIlac>? gecmis = null,
        IReadOnlyDictionary<string, decimal>? laboratuvarDegerleri = null)
    {
        ArgumentNullException.ThrowIfNull(recete);
        Recete = recete;
        Raporlar = (raporlar ?? []).Where(r => r.HastaId == recete.HastaId).DistinctBy(r => r.Id).ToDictionary(r => r.Id);
        var enEski = recete.Tarih.AddDays(-GecmisGunSayisi);
        Gecmis = (gecmis ?? []).Where(g => g.Tarih <= recete.Tarih && g.Tarih >= enEski).OrderByDescending(g => g.Tarih).ToList().AsReadOnly();
        LaboratuvarDegerleri = (laboratuvarDegerleri ?? new Dictionary<string, decimal>())
            .ToDictionary(d => TurkceArama.Katla(d.Key.Trim()), d => d.Value);
    }

    public Recete Recete { get; }

    public DateOnly Tarih => Recete.Tarih;

    public IReadOnlyDictionary<Guid, Rapor> Raporlar { get; }

    public IReadOnlyList<GecmisIlac> Gecmis { get; }

    public IReadOnlyDictionary<string, decimal> LaboratuvarDegerleri { get; }

    public Rapor? KaleminRaporu(ReceteKalemi kalem) =>
        kalem.RaporId is { } id && Raporlar.TryGetValue(id, out var rapor) ? rapor : null;

    public decimal? LaboratuvarDegeri(string test) =>
        LaboratuvarDegerleri.TryGetValue(TurkceArama.Katla(test.Trim()), out var deger) ? deger : null;
}
