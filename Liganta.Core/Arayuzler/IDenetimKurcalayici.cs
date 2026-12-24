namespace Liganta.Core.Arayuzler;

public interface IDenetimKurcalayici
{
    Task<string> KurcalaAsync(CancellationToken iptal = default);
}
