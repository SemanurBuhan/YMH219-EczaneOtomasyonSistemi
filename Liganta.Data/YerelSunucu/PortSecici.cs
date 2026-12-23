using System.Net;
using System.Net.Sockets;

namespace Liganta.Data.YerelSunucu;

public static class PortSecici
{
    public static int Sec(int ilkPort, int adet, Func<int, bool>? bosMu = null)
    {
        var denetle = bosMu ?? BosMu;
        for (var port = ilkPort; port < ilkPort + adet; port++)
        {
            if (denetle(port))
            {
                return port;
            }
        }
        throw new YerelSunucuHatasi($"Veritabanı için boş bağlantı noktası bulunamadı ({ilkPort}-{ilkPort + adet - 1}).");
    }

    public static bool BosMu(int port)
    {
        var dinleyici = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
        try
        {
            dinleyici.Start();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
        finally
        {
            dinleyici.Stop();
        }
    }
}
