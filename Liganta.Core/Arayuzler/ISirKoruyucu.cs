namespace Liganta.Core.Arayuzler;

public interface ISirKoruyucu
{
    byte[] Koru(byte[] acik);

    byte[] Coz(byte[] korunan);
}
