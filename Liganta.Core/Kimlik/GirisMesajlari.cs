namespace Liganta.Core.Kimlik;

public static class GirisMesajlari
{
    public const int UyariVerilecekKalanHak = 2;

    public const string BosAlan = "Adınıza dokunun ya da kullanıcı adınızı yazın, sonra parolanızı girin.";

    public const string ParolaYanlis = "Parola yanlış. Büyük ve küçük harfe dikkat ederek tekrar deneyin.";

    public const string KullaniciBulunamadi = "Kullanıcı adı ya da parola yanlış. İkisini de büyük ve küçük harfe dikkat ederek tekrar yazın.";

    public const string HesapPasif = "Hesabınız kapatılmış. Eczacıyla görüşün.";

    public const string EczacidanSifirlama = "Parolanızı unuttuysanız eczacıdan sıfırlamasını isteyin.";

    public const string EczaciIcinSifirlama = "Parolanızı unuttuysanız başka bir eczacı hesabıyla sıfırlatın.";

    public static string SifirlamaYolu(Rol? rol) => rol == Rol.Eczaci ? EczaciIcinSifirlama : EczacidanSifirlama;

    public static string ParolaYanlisMesaji(Rol rol, int kalanHak)
    {
        var mesaj = $"{ParolaYanlis} {SifirlamaYolu(rol)}";
        return kalanHak is > 0 and <= UyariVerilecekKalanHak
            ? $"{mesaj} {kalanHak} deneme hakkınız kaldı; hakkınız bitince hesabınız {Kullanici.KilitDakikasi} dakika kilitlenir."
            : mesaj;
    }

    public static string KullaniciBulunamadiMesaji() => $"{KullaniciBulunamadi} {EczacidanSifirlama}";

    public static string KilitliMesaji(Rol rol, int kalanDakika, bool yeniKilitlendi)
    {
        var giris = yeniKilitlendi
            ? $"Art arda {Kullanici.EnFazlaHataliGiris} kez yanlış parola girildiği için hesabınız {Kullanici.KilitDakikasi} dakika kilitlendi."
            : "Art arda yanlış parola girildiği için hesabınız geçici olarak kilitli.";
        var yol = rol == Rol.Eczaci
            ? "ya da başka bir eczacı hesabıyla parolanızı sıfırlatın; sıfırlanınca kilit hemen açılır."
            : "ya da eczacıdan parolanızı sıfırlamasını isteyin; sıfırlanınca kilit hemen açılır.";
        return $"{giris} {kalanDakika} dakika sonra tekrar deneyin {yol}";
    }

    public static int DakikayaYuvarla(TimeSpan sure) => Math.Max(1, (int)Math.Ceiling(sure.TotalMinutes));
}
