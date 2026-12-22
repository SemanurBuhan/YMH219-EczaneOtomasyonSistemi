using Liganta.Core.DisSistemler;

namespace Liganta.UI.Ekranlar.Ayarlar;

public interface IDemoPaneliGorunumu
{
    void DurumlariGoster(IReadOnlyDictionary<DisSistemTuru, SimulatorDurumu> durumlar);

    void SenaryoyuGoster(ReceteSenaryosu senaryo);

    void BildirimGoster(string mesaj, bool hata);

    void MesgulGoster(bool mesgul);

    bool OnayIste(string metin, string onayMetni);

    void GirisEkraninaDon();
}

public interface IDemoVeriSifirlayici
{
    Task SifirlaAsync(string? sifirlayanKullaniciAdi, CancellationToken iptal, IProgress<string>? ilerleme = null);
}
