using Liganta.Core.Cariler;
using Liganta.Core.Hastalar;
using Liganta.Core.Its;
using Liganta.Core.Kalicilik;
using Liganta.Core.Kasalar;
using Liganta.Core.Kimlik;
using Liganta.Core.Receteler;
using Liganta.Core.Satislar;
using Liganta.Core.Stok.Hatalar;
using Liganta.Core.StokDosyasi;

namespace Liganta.UI.Ortak;

public static class BilinenHatalar
{
    public static bool KullaniciyaAitMi(Exception hata) => hata is
        ItsHatasi or StokHatasi or CariHatasi or HastaHatasi or KasaHatasi or SatisHatasi or ReceteHatasi or
        StokDosyasiOkunamadiHatasi or YetkisizIslemHatasi or OturumGecersizHatasi or KayitCakismasiHatasi or ArgumentException;
}
