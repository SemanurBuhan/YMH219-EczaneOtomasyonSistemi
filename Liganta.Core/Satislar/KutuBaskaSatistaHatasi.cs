namespace Liganta.Core.Satislar;

public sealed class KutuBaskaSatistaHatasi : Exception
{
    public KutuBaskaSatistaHatasi(IReadOnlyList<string> urunAdlari, bool sepettenCikarildi)
        : base(MesajOlustur(urunAdlari, sepettenCikarildi))
    {
        UrunAdlari = urunAdlari;
        SepettenCikarildi = sepettenCikarildi;
    }

    public IReadOnlyList<string> UrunAdlari { get; }

    public bool SepettenCikarildi { get; }

    public static string MesajOlustur(IReadOnlyList<string> urunAdlari, bool sepettenCikarildi)
    {
        ArgumentNullException.ThrowIfNull(urunAdlari);
        var adlar = string.Join(", ", urunAdlari);
        var kutu = urunAdlari.Count == 1 ? "kutusu" : "kutuları";
        return sepettenCikarildi
            ? $"Bu kutu az önce başka bir satışta kullanıldı, sepetten çıkarıldı ({adlar} {kutu}). Rafta başka kutu varsa onu okutun. Ödeme alınmadı."
            : $"Bu kutu az önce başka bir satışta kullanıldı ({adlar} {kutu}). Satışta ödeme olduğu için satır silinemedi; satışı iptal edip yeniden başlatın. Bu ödeme alınmadı.";
    }
}
