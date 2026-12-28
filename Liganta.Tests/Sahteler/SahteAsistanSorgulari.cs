using Liganta.Core.Arayuzler;
using Liganta.Core.Asistan;
using Liganta.Core.Metin;
using Liganta.Core.Sut.Takip;

namespace Liganta.Tests.Sahteler;

public sealed class SahteAsistanSorgulari : IAsistanSorgulari
{
    public List<UrunStokSatiri> Urunler { get; } = [];

    public List<MiadSatiri> Miadlar { get; } = [];

    public SatisToplami Satis { get; set; } = new(0, 0m);

    public List<CokSatanSatiri> CokSatanlar { get; } = [];

    public ReceteSayilari Receteler { get; set; } = new(0, 0, 0);

    public int GidenKutusu { get; set; }

    public int Hasta { get; set; }

    public VeresiyeToplami Veresiye { get; set; } = new(0, 0m);

    public List<SutDuyurusu> SutDuyurulari { get; } = [];

    public List<string> HastaAdlari { get; } = [];

    public List<string> Cagrilar { get; } = [];

    public (DateTime Bas, DateTime Bit)? SonAralik { get; private set; }

    public Task<IReadOnlyList<UrunStokSatiri>> UrunStokAraAsync(string aranan, int enFazla, CancellationToken iptal = default)
    {
        Cagrilar.Add($"{nameof(UrunStokAraAsync)}:{aranan}");
        var kelimeler = aranan.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Task.FromResult<IReadOnlyList<UrunStokSatiri>>(Urunler.Where(u => kelimeler.All(k => TurkceArama.Iceriyor(u.Ad, k))).Take(enFazla).ToList());
    }

    public Task<IReadOnlyList<UrunStokSatiri>> KritikStokAsync(CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(KritikStokAsync));
        return Task.FromResult<IReadOnlyList<UrunStokSatiri>>(Urunler.Where(u => u.KritikMi && !u.TukendiMi).ToList());
    }

    public Task<int> TukenenUrunSayisiAsync(CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(TukenenUrunSayisiAsync));
        return Task.FromResult(Urunler.Count(u => u.TukendiMi));
    }

    public Task<IReadOnlyList<MiadSatiri>> MiadiYaklasanAsync(DateOnly sonTarih, CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(MiadiYaklasanAsync));
        return Task.FromResult<IReadOnlyList<MiadSatiri>>(Miadlar.Where(m => m.SonKullanma <= sonTarih).ToList());
    }

    public Task<SatisToplami> SatisToplamiAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(SatisToplamiAsync));
        SonAralik = (baslangicUtc, bitisUtc);
        return Task.FromResult(Satis);
    }

    public Task<IReadOnlyList<CokSatanSatiri>> EnCokSatanlarAsync(DateTime baslangicUtc, DateTime bitisUtc, int enFazla, CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(EnCokSatanlarAsync));
        SonAralik = (baslangicUtc, bitisUtc);
        return Task.FromResult<IReadOnlyList<CokSatanSatiri>>(CokSatanlar.Take(enFazla).ToList());
    }

    public Task<ReceteSayilari> ReceteSayilariAsync(DateTime baslangicUtc, DateTime bitisUtc, CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(ReceteSayilariAsync));
        return Task.FromResult(Receteler);
    }

    public Task<int> GidenKutusundakiReceteSayisiAsync(CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(GidenKutusundakiReceteSayisiAsync));
        return Task.FromResult(GidenKutusu);
    }

    public Task<int> HastaSayisiAsync(CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(HastaSayisiAsync));
        return Task.FromResult(Hasta);
    }

    public Task<VeresiyeToplami> VeresiyeToplamiAsync(CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(VeresiyeToplamiAsync));
        return Task.FromResult(Veresiye);
    }

    public Task<IReadOnlyList<SutDuyurusu>> SutDuyurulariAsync(DateTime kararBaslangicUtc, CancellationToken iptal = default)
    {
        Cagrilar.Add(nameof(SutDuyurulariAsync));
        return Task.FromResult<IReadOnlyList<SutDuyurusu>>(SutDuyurulari.Where(d => d.Durum == SutDuyuruDurumu.Bekliyor || d.KararZamani >= kararBaslangicUtc).ToList());
    }

    public Task<IReadOnlyList<string>> HastaAdlariAsync(CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<string>>(HastaAdlari.ToList());
}
