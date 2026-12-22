namespace Liganta.Core.Asistan;

public sealed record AsistanYaniti
{
    public AsistanYaniti(string metin, YanitKaynagi kaynak, IReadOnlyList<string>? maddeler = null, bool numarali = false, ProgramEkrani? hedef = null, string? not = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metin);
        Metin = metin.Trim();
        Kaynak = kaynak;
        Maddeler = (maddeler ?? []).Where(m => !string.IsNullOrWhiteSpace(m)).ToList().AsReadOnly();
        Numarali = numarali;
        Hedef = hedef;
        Not = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
    }

    public string Metin { get; }

    public YanitKaynagi Kaynak { get; }

    public IReadOnlyList<string> Maddeler { get; }

    public bool Numarali { get; }

    public ProgramEkrani? Hedef { get; }

    public string? Not { get; }

    public string KaynakMetni => Kaynak switch
    {
        YanitKaynagi.HazirRehber => "Kaynak: programın hazır rehberi",
        YanitKaynagi.Sozluk => "Kaynak: programın sözlüğü",
        YanitKaynagi.ProgramKayitlari => "Kaynak: programın kayıtları (hazır sorgu)",
        YanitKaynagi.AnaModel => "Yanıtı yapay zekâ üretti",
        YanitKaynagi.YedekModel => "Yanıtı yedek yapay zekâ üretti",
        _ => "Yapay zekâya ulaşılamadı; programın hazır bilgisi"
    };

    public string SohbetMetni => Maddeler.Count == 0
        ? Metin
        : Metin + Environment.NewLine + string.Join(Environment.NewLine, Maddeler.Select((m, i) => Numarali ? $"{i + 1}. {m}" : $"- {m}"));
}
