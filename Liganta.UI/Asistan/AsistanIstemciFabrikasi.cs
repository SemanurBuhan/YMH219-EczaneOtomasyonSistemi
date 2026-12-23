using System.ClientModel;
using System.ClientModel.Primitives;
using Liganta.Core.Asistan;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;

namespace Liganta.UI.Asistan;

public static class AsistanIstemciFabrikasi
{
    public static YedekliSohbetIstemcisi Olustur(Ayarlar ayarlar, TimeProvider saat)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(saat);
        var model = ayarlar.AsistanModelAyarlari;
        var istemci = new YedekliSohbetIstemcisi(null, null, model, saat);
        Yenile(istemci, ayarlar);
        return istemci;
    }

    public static void Yenile(YedekliSohbetIstemcisi istemci, Ayarlar ayarlar)
    {
        ArgumentNullException.ThrowIfNull(istemci);
        ArgumentNullException.ThrowIfNull(ayarlar);
        var model = ayarlar.AsistanModelAyarlari;
        istemci.IstemcileriDegistir(
            IstemciOlustur(ayarlar.GroqAnahtari, model.AnaModel, ayarlar.AsistanAnaAdresi, model.AnaZamanAsimi),
            IstemciOlustur(ayarlar.GeminiAnahtari, model.YedekModel, ayarlar.AsistanYedekAdresi, model.YedekZamanAsimi));
    }

    public static IChatClient? IstemciOlustur(string? anahtar, string model, Uri adres, TimeSpan zamanAsimi)
    {
        if (string.IsNullOrWhiteSpace(anahtar))
        {
            return null;
        }
        var secenekler = new OpenAIClientOptions
        {
            Endpoint = adres,
            RetryPolicy = new ClientRetryPolicy(0),
            NetworkTimeout = zamanAsimi
        };
        var istemci = new ChatClient(model, new ApiKeyCredential(anahtar), secenekler).AsIChatClient();
        return new DusukAkilYurutmeIstemcisi(istemci);
    }

    private sealed class DusukAkilYurutmeIstemcisi(IChatClient ic) : DelegatingChatClient(ic)
    {
        public override Task<ChatResponse> GetResponseAsync(IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            base.GetResponseAsync(messages, Ayarla(options), cancellationToken);

        public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            base.GetStreamingResponseAsync(messages, Ayarla(options), cancellationToken);

        private static ChatOptions Ayarla(ChatOptions? options)
        {
            var kopya = options?.Clone() ?? new ChatOptions();
            kopya.RawRepresentationFactory = _ => new ChatCompletionOptions { ReasoningEffortLevel = ChatReasoningEffortLevel.Low };
            return kopya;
        }
    }
}
