namespace Liganta.Core.Kimlik;

public sealed class YetkisizIslemHatasi : Exception
{
    public Yetki Yetki { get; }

    public bool OturumAcikMi { get; }

    public YetkisizIslemHatasi(Yetki yetki, bool oturumAcikMi)
        : base(MesajOlustur(yetki, oturumAcikMi))
    {
        Yetki = yetki;
        OturumAcikMi = oturumAcikMi;
    }

    private static string MesajOlustur(Yetki yetki, bool oturumAcikMi)
    {
        var yetkiAdi = RolYetkileri.YetkiAdi(yetki);
        return oturumAcikMi
            ? $"Bu işlem için yetkiniz yok: {yetkiAdi}. Eczacıya danışın."
            : $"Bu işlem için giriş yapmalısınız: {yetkiAdi}. Önce kullanıcı adınız ve parolanızla giriş yapın.";
    }
}
