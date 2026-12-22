using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace Liganta.Tests.Sahteler;

public sealed class SahteSohbetIstemcisi : IChatClient
{
    private readonly Queue<Func<IList<ChatMessage>, CancellationToken, Task<ChatResponse>>> _yanitlar = new();

    public List<IList<ChatMessage>> Cagrilar { get; } = [];

    public List<ChatOptions?> Secenekler { get; } = [];

    public int CagriSayisi => Cagrilar.Count;

    public Func<IList<ChatMessage>, CancellationToken, Task<ChatResponse>>? Varsayilan { get; set; }

    public SahteSohbetIstemcisi Yanit(string metin)
    {
        _yanitlar.Enqueue((_, _) => Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, metin))));
        return this;
    }

    public SahteSohbetIstemcisi Hata(Exception hata)
    {
        _yanitlar.Enqueue((_, _) => Task.FromException<ChatResponse>(hata));
        return this;
    }

    public SahteSohbetIstemcisi Takil()
    {
        _yanitlar.Enqueue(async (_, iptal) =>
        {
            await Task.Delay(Timeout.Infinite, iptal);
            throw new InvalidOperationException();
        });
        return this;
    }

    public string TumMetin => string.Join("\n", Cagrilar.SelectMany(c => c).Select(m => m.Text));

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var liste = messages.ToList();
        Cagrilar.Add(liste);
        Secenekler.Add(options);
        if (_yanitlar.TryDequeue(out var yanit))
        {
            return yanit(liste, cancellationToken);
        }
        if (Varsayilan is not null)
        {
            return Varsayilan(liste, cancellationToken);
        }
        throw new InvalidOperationException("Sahte istemcide sırada yanıt yok.");
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var yanit = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var parca in yanit.ToChatResponseUpdates())
        {
            yield return parca;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
