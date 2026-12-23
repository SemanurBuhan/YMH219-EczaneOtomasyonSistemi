namespace Liganta.Core.Its;

public sealed class ItsHatasi(string mesaj, Exception? icHata = null) : Exception(mesaj, icHata);
