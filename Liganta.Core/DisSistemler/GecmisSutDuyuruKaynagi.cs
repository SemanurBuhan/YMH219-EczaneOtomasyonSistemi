using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Liganta.Core.Arayuzler;
using Liganta.Core.Sut;
using Liganta.Core.Sut.Takip;

namespace Liganta.Core.DisSistemler;

public sealed class GecmisSutDuyuruKaynagi : ISutDuyuruKaynagi
{
    private const string KaynakDosyasi = "Liganta.Core.sut-gecmis-duyurular.json";

    private static readonly JsonSerializerOptions Okuma = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions KosulYazimi = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly Lazy<IReadOnlyList<Kayit>> Kayitlar = new(KayitlariOku);

    private readonly Random _rastgele;

    public GecmisSutDuyuruKaynagi(Random? rastgele = null)
    {
        _rastgele = rastgele ?? Random.Shared;
    }

    public bool OrnekMi => true;

    public async Task<IReadOnlyList<SutDuyuruTaslagi>> DuyurulariGetirAsync(DateOnly bugun, CancellationToken iptal = default)
    {
        var ornekler = await new OrnekSutDuyuruKaynagi().DuyurulariGetirAsync(bugun, iptal);
        return
        [
            .. Kayitlar.Value.Where(k => k.IlkTaramada).Select(k => k.Taslak()),
            .. ornekler.Where(o => o.Kural.Kod == RiskliGrupKurallari.GabapentinTaniKodu)
        ];
    }

    public Task<IReadOnlyList<SutDuyuruTaslagi>> SiradakileriGetirAsync(DateOnly bugun, CancellationToken iptal = default)
    {
        var siradakiler = Kayitlar.Value.Where(k => !k.IlkTaramada).Select(k => k.Taslak()).ToArray();
        _rastgele.Shuffle(siradakiler);
        return Task.FromResult<IReadOnlyList<SutDuyuruTaslagi>>(siradakiler);
    }

    private static IReadOnlyList<Kayit> KayitlariOku()
    {
        using var akis = typeof(GecmisSutDuyuruKaynagi).Assembly.GetManifestResourceStream(KaynakDosyasi)
            ?? throw new SutHatasi("Geçmiş SUT duyuruları programın içinde bulunamadı.");
        return JsonSerializer.Deserialize<List<Kayit>>(akis, Okuma)
            ?? throw new SutHatasi("Geçmiş SUT duyuruları okunamadı.");
    }

    private sealed record Kayit(
        string KaynakNo,
        SutDuyuruTuru Tur,
        DateOnly YayinTarihi,
        DateOnly YururlukTarihi,
        bool IlkTaramada,
        string Baslik,
        string NeDegisti,
        string KimiEtkiler,
        string AsilMetin,
        KuralKaydi Kural)
    {
        public SutDuyuruTaslagi Taslak() =>
            new(KaynakNo, Tur, YayinTarihi, Baslik, NeDegisti, KimiEtkiler, YururlukTarihi, AsilMetin, Kural.Taslak());
    }

    private sealed record KuralKaydi(
        string Kod,
        string Aciklama,
        SutKuralTipi Tip,
        SutKapsamTipi KapsamTipi,
        string KapsamDegeri,
        JsonElement Kosul,
        SutKuralSonucu Sonuc,
        string Kaynak)
    {
        public SutKuralTaslagi Taslak() =>
            new(Kod, null, Aciklama, Tip, KapsamTipi, KapsamDegeri, JsonSerializer.Serialize(Kosul, KosulYazimi), Sonuc, Kaynak);
    }
}
