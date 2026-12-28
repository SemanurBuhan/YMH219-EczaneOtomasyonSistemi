using Liganta.Core.Sut.Takip;

namespace Liganta.Core.Asistan;

public static class SutMesaji
{
    private const string NotSonu = "Onaylayana kadar reçete kontrolüne girmez.";

    public static AsistanYaniti Bekleyenler(IReadOnlyList<SutDuyurusu> duyurular, Func<SutDuyurusu, SutOzeti> ozet, int sinir, bool sonradanMi = false)
    {
        ArgumentNullException.ThrowIfNull(duyurular);
        ArgumentNullException.ThrowIfNull(ozet);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sinir);
        if (duyurular.Count == 0)
        {
            throw new ArgumentException("En az bir duyuru gerekir.", nameof(duyurular));
        }
        var gosterilen = duyurular.Take(sinir).Select(d => (Duyuru: d, Ozet: ozet(d))).ToList();
        var etiketler = duyurular.Select(SutDuyuruMetni.Etiket).Distinct().ToList();
        var maddeler = gosterilen
            .Select(x => $"{(etiketler.Count > 1 && SutDuyuruMetni.Etiket(x.Duyuru) == SutDuyuruMetni.OrnekEtiketi ? SutDuyuruMetni.OrnekEtiketi + ": " : string.Empty)}{x.Ozet.Metin} ({SutDuyuruMetni.KisaKaynak(x.Duyuru)})")
            .ToList();
        if (duyurular.Count > sinir)
        {
            maddeler.Add($"{duyurular.Count - sinir} duyuru daha var.");
        }
        return new AsistanYaniti(
            $"Onayınızı bekleyen {duyurular.Count} {(sonradanMi ? "yeni " : string.Empty)}SUT değişikliği var.",
            Kaynak(gosterilen.Select(x => x.Ozet).ToList()),
            maddeler,
            hedef: ProgramEkrani.SutTakibi,
            not: etiketler.Count == 1 ? $"{etiketler[0]}. {NotSonu}" : $"Geçmiş ve örnek duyurular. {NotSonu}");
    }

    public static AsistanYaniti KararVerilenler(IReadOnlyList<SutDuyurusu> duyurular, int gun, int sinir)
    {
        ArgumentNullException.ThrowIfNull(duyurular);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sinir);
        var kararlar = duyurular
            .Where(d => d.Durum is SutDuyuruDurumu.Onaylandi or SutDuyuruDurumu.KuralHatali)
            .OrderByDescending(d => d.KararZamani)
            .ToList();
        if (kararlar.Count == 0)
        {
            return new AsistanYaniti($"Son {gun} günde yeni SUT duyurusu yok.", YanitKaynagi.ProgramKayitlari, hedef: ProgramEkrani.SutTakibi);
        }
        var maddeler = kararlar.Take(sinir)
            .Select(d => $"{d.Baslik}: {(d.Durum == SutDuyuruDurumu.Onaylandi ? "onaylandı" : "kural hatalı bulundu")} ({SutDuyuruMetni.KisaKaynak(d)})")
            .ToList();
        if (kararlar.Count > sinir)
        {
            maddeler.Add($"{kararlar.Count - sinir} duyuru daha var.");
        }
        return new AsistanYaniti(
            $"Onayınızı bekleyen SUT değişikliği yok. Son {gun} günde karar verilenler:",
            YanitKaynagi.ProgramKayitlari,
            maddeler,
            hedef: ProgramEkrani.SutTakibi);
    }

    private static YanitKaynagi Kaynak(IReadOnlyList<SutOzeti> ozetler)
    {
        if (ozetler.All(o => o.YapayZekaMi))
        {
            return YanitKaynagi.SutOzetiYapayZeka;
        }
        return ozetler.Any(o => o.YapayZekaMi) ? YanitKaynagi.SutOzetiKarisik : YanitKaynagi.SutOzetiHazir;
    }
}
