using Microsoft.EntityFrameworkCore;

namespace Liganta.Data.Repolar;

internal static class BaglamUzantilari
{
    public static void IzlenmiyorsaGuncelle<T>(this LigantaDbContext baglam, T varlik)
        where T : class
    {
        if (baglam.Entry(varlik).State == EntityState.Detached)
        {
            baglam.Update(varlik);
        }
    }
}
