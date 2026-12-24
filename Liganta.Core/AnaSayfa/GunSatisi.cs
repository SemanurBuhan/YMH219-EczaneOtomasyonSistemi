using Liganta.Core.Raporlar;
using Liganta.Core.Urunler;

namespace Liganta.Core.AnaSayfa;

public sealed record GunSatisi(GunlukSatisOzeti Bugun, GunlukSatisOzeti Dun)
{
    public string TutarMetni => Para.Metin(Bugun.Toplam);

    public string AciklamaMetni
    {
        get
        {
            var bugun = Bugun.SatisSayisi == 0
                ? "Bugün henüz satış yok"
                : Bugun.ReceteliSayisi == 0
                    ? $"{Bugun.SatisSayisi} satış"
                    : $"{Bugun.SatisSayisi} satış, {Bugun.ReceteliSayisi} tanesi reçeteli";
            return $"{bugun}. Dün {Para.Metin(Dun.Toplam)}";
        }
    }
}
