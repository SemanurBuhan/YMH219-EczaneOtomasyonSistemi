namespace Liganta.Core.Its;

public sealed class ItsBaglantiHatasi(string mesaj, Exception? icHata = null) : Exception(mesaj, icHata);
