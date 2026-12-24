namespace Liganta.Core.StokDosyasi;

public static class StokDosyasiSinirlari
{
    public const int EnFazlaSatir = 20000;

    public const long EnFazlaBayt = 20L * 1024 * 1024;

    public const long EnFazlaAcilmisBayt = 200L * 1024 * 1024;

    public const int EnFazlaMiktar = 10000;

    public static void SatirSayisiDenetle(int satirSayisi)
    {
        if (satirSayisi > EnFazlaSatir)
        {
            throw new StokDosyasiOkunamadiHatasi($"Dosyada {EnFazlaSatir:N0} satırdan fazla kayıt var. Dosyayı bölüp parça parça yükleyin.");
        }
    }
}
