using Liganta.Core.Arayuzler;
using Liganta.Core.DisSistemler.EReceteUretimi;
using Liganta.Core.Sut;
using Liganta.Core.Urunler;
using Liganta.Data.Demo;

namespace Liganta.Tests.Sahteler;

public sealed class SahteEReceteUretimKaynagi : IEReceteUretimKaynagi
{
    public static readonly (string Ad, string EtkenMadde, string Atc, ReceteTuru Renk)[] DemoIlaclari =
    [
        ("Parasetamol 500 mg 20 tablet", "Parasetamol", "N02BE01", ReceteTuru.Normal),
        ("İbuprofen 400 mg 20 film tablet", "İbuprofen", "M01AE01", ReceteTuru.Normal),
        ("Naproksen sodyum 550 mg 20 film tablet", "Naproksen sodyum", "M01AE02", ReceteTuru.Normal),
        ("Diklofenak sodyum 75 mg 20 tablet", "Diklofenak sodyum", "M01AB05", ReceteTuru.Normal),
        ("Asetilsalisilik asit 100 mg 30 tablet", "Asetilsalisilik asit", "B01AC06", ReceteTuru.Normal),
        ("Amoksisilin 1000 mg 16 film tablet", "Amoksisilin", "J01CA04", ReceteTuru.Normal),
        ("Amoksisilin ve klavulanik asit 1000 mg 14 film tablet", "Amoksisilin, klavulanik asit", "J01CR02", ReceteTuru.Normal),
        ("Sefuroksim aksetil 500 mg 10 film tablet", "Sefuroksim aksetil", "J01DC02", ReceteTuru.Normal),
        ("Azitromisin 500 mg 3 film tablet", "Azitromisin", "J01FA10", ReceteTuru.Normal),
        ("Klaritromisin 500 mg 14 film tablet", "Klaritromisin", "J01FA09", ReceteTuru.Normal),
        ("Siprofloksasin 500 mg 14 film tablet", "Siprofloksasin", "J01MA02", ReceteTuru.Normal),
        ("Atorvastatin 20 mg 30 film tablet", "Atorvastatin", "C10AA05", ReceteTuru.Normal),
        ("Rosuvastatin 10 mg 28 film tablet", "Rosuvastatin", "C10AA07", ReceteTuru.Normal),
        ("Ezetimib 10 mg 28 tablet", "Ezetimib", "C10AX09", ReceteTuru.Normal),
        ("Metformin 1000 mg 100 film tablet", "Metformin hidroklorür", "A10BA02", ReceteTuru.Normal),
        ("Gliklazid 60 mg 30 değiştirilmiş salımlı tablet", "Gliklazid", "A10BB09", ReceteTuru.Normal),
        ("Amlodipin 10 mg 30 tablet", "Amlodipin besilat", "C08CA01", ReceteTuru.Normal),
        ("Ramipril 5 mg 28 tablet", "Ramipril", "C09AA05", ReceteTuru.Normal),
        ("Valsartan 160 mg 28 film tablet", "Valsartan", "C09CA03", ReceteTuru.Normal),
        ("Metoprolol süksinat 50 mg 30 uzatılmış salımlı tablet", "Metoprolol süksinat", "C07AB02", ReceteTuru.Normal),
        ("Levotiroksin sodyum 100 mcg 50 tablet", "Levotiroksin sodyum", "H03AA01", ReceteTuru.Normal),
        ("Pantoprazol 40 mg 28 enterik tablet", "Pantoprazol", "A02BC02", ReceteTuru.Normal),
        ("Omeprazol 20 mg 28 kapsül", "Omeprazol", "A02BC01", ReceteTuru.Normal),
        ("Lansoprazol 30 mg 28 kapsül", "Lansoprazol", "A02BC03", ReceteTuru.Normal),
        ("Montelukast 10 mg 28 film tablet", "Montelukast sodyum", "R03DC03", ReceteTuru.Normal),
        ("Setirizin 10 mg 20 film tablet", "Setirizin dihidroklorür", "R06AE07", ReceteTuru.Normal),
        ("Desloratadin 5 mg 20 film tablet", "Desloratadin", "R06AX27", ReceteTuru.Normal),
        ("Salbutamol 100 mcg inhaler 200 doz", "Salbutamol", "R03AC02", ReceteTuru.Normal),
        ("Flutikazon propiyonat 50 mcg nazal sprey 120 doz", "Flutikazon propiyonat", "R01AD08", ReceteTuru.Normal),
        ("Gabapentin 300 mg 50 kapsül", "Gabapentin", "N02BF01", ReceteTuru.Normal),
        ("Sertralin 50 mg 28 film tablet", "Sertralin", "N06AB06", ReceteTuru.Normal),
        ("Essitalopram 10 mg 28 film tablet", "Essitalopram", "N06AB10", ReceteTuru.Normal),
        ("Finasterid 5 mg 28 film tablet", "Finasterid", "G04CB01", ReceteTuru.Normal),
        ("Enoksaparin sodyum 4000 IU 2 kullanıma hazır enjektör", "Enoksaparin sodyum", "B01AB05", ReceteTuru.Normal),
        ("Varfarin sodyum 5 mg 25 tablet", "Varfarin sodyum", "B01AA03", ReceteTuru.Normal),
        ("Klopidogrel 75 mg 28 film tablet", "Klopidogrel", "B01AC04", ReceteTuru.Normal),
        ("Morfin sülfat 10 mg 30 tablet", "Morfin sülfat", "N02AA01", ReceteTuru.Kirmizi),
        ("Fentanil 25 mcg/saat 5 transdermal flaster", "Fentanil", "N02AB03", ReceteTuru.Kirmizi),
        ("Metilfenidat 10 mg 30 tablet", "Metilfenidat hidroklorür", "N06BA04", ReceteTuru.Kirmizi),
        ("Alprazolam 0,5 mg 30 tablet", "Alprazolam", "N05BA12", ReceteTuru.Yesil),
        ("Diazepam 10 mg 25 tablet", "Diazepam", "N05BA01", ReceteTuru.Yesil),
        ("Klonazepam 2 mg 30 tablet", "Klonazepam", "N03AE01", ReceteTuru.Yesil)
    ];

    public SahteEReceteUretimKaynagi(bool titckStogu = false)
    {
        Ilaclar = titckStogu
            ? DemoUrunKatalogu.Ilaclar.Select((i, sira) => new UretimIlaci(new Guid(sira + 1, 0, 0, new byte[8]), i.Ad, i.EtkenMadde, i.AtcKodu, i.ReceteTuru)).ToList()
            : DemoIlaclari.Select((i, sira) => new UretimIlaci(new Guid(sira + 1, 0, 0, new byte[8]), i.Ad, i.EtkenMadde, i.Atc, i.Renk)).ToList();
    }

    public List<UretimIlaci> Ilaclar { get; }

    public List<UretimHastasi> Hastalar { get; } =
    [
        new(new Guid(101, 0, 0, new byte[8]), "Mehmet Kaya", "10000000146", new DateOnly(1958, 3, 15), HastaCinsiyeti.Erkek),
        new(new Guid(102, 0, 0, new byte[8]), "Fatma Şahin", null, new DateOnly(1964, 3, 15), HastaCinsiyeti.Kadin),
        new(new Guid(103, 0, 0, new byte[8]), "Hasan Çelik", null, new DateOnly(2016, 3, 15), HastaCinsiyeti.Erkek)
    ];

    public List<SutKurali> Kurallar { get; } = RiskliGrupKurallari.Olustur(new DateOnly(2026, 1, 1), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).ToList();

    public Dictionary<Guid, List<GecmisIlac>> Gecmisler { get; } = [];

    public int SorguSayisi { get; private set; }

    public Task<IReadOnlyList<UretimIlaci>> StoktakiIlaclarAsync(DateOnly bugun, CancellationToken iptal = default)
    {
        SorguSayisi++;
        return Task.FromResult<IReadOnlyList<UretimIlaci>>(Ilaclar.ToList());
    }

    public Task<IReadOnlyList<UretimHastasi>> HastalarAsync(CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<UretimHastasi>>(Hastalar.ToList());

    public Task<IReadOnlyList<SutKurali>> KurallarAsync(DateOnly tarih, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SutKurali>>(Kurallar.ToList());

    public Task<IReadOnlyList<GecmisIlac>> GecmisAsync(Guid hastaId, DateOnly tarih, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<GecmisIlac>>(Gecmisler.TryGetValue(hastaId, out var liste) ? liste.ToList() : []);

    public IReadOnlyList<GecmisIlac> HastaninGecmisi(string adSoyad) =>
        Hastalar.FirstOrDefault(h => h.AdSoyad == adSoyad) is { } hasta && Gecmisler.TryGetValue(hasta.Id, out var liste) ? liste : [];
}
