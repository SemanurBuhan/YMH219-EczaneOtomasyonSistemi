namespace Liganta.Core.DisSistemler;

public sealed record MedulaSonucu(MedulaSonucTuru Tur, string Mesaj, string? ProvizyonNo = null, EReceteBilgisi? EReceteBilgisi = null, IReadOnlyList<string>? EReceteNolari = null)
{
    public bool OnaylandiMi => Tur == MedulaSonucTuru.Onaylandi;

    public bool BaglantiSorunuMu => Tur is MedulaSonucTuru.BaglantiYok or MedulaSonucTuru.ZamanAsimi;

    public static MedulaSonucu Sorgulandi(EReceteBilgisi bilgi) =>
        new(MedulaSonucTuru.Onaylandi, $"{bilgi.EReceteNo} numaralı e-reçete MEDULA'dan geldi ({bilgi.Ilaclar.Count} ilaç).", null, bilgi);

    public static MedulaSonucu HastaReceteleri(IReadOnlyList<string> eReceteNolari) =>
        new(MedulaSonucTuru.Onaylandi, $"Hastanın karşılanmamış {eReceteNolari.Count} e-reçetesi var.", null, null, eReceteNolari);

    public static MedulaSonucu Onaylandi(string eReceteNo, string provizyonNo) =>
        new(MedulaSonucTuru.Onaylandi, $"{eReceteNo} numaralı reçete MEDULA'ya kaydedildi. Provizyon no: {provizyonNo}.", provizyonNo);

    public static MedulaSonucu Reddedildi(string neden) =>
        new(MedulaSonucTuru.Reddedildi, $"MEDULA reçeteyi kabul etmedi: {neden}");

    public static MedulaSonucu BaglantiYok(string sistemAdi) =>
        new(MedulaSonucTuru.BaglantiYok, $"{sistemAdi}'ya şu an ulaşılamıyor.");

    public static MedulaSonucu ZamanAsimi(string sistemAdi, TimeSpan sure) =>
        new(MedulaSonucTuru.ZamanAsimi, $"{sistemAdi} {(int)sure.TotalSeconds} saniyedir yanıt vermiyor.");

    public static MedulaSonucu IptalEdildi() =>
        new(MedulaSonucTuru.IptalEdildi, "MEDULA isteği iptal edildi.");
}
