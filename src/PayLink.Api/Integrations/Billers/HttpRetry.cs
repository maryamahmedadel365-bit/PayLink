using System.Net;

namespace PayLink.Api.Integrations.Billers;

internal static class HttpRetry
{
    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, Func<HttpRequestMessage> requestFactory, int maxRetries,
        CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = requestFactory();
            try
            {
                var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if (attempt < maxRetries && (response.StatusCode == HttpStatusCode.TooManyRequests ||
                    (int)response.StatusCode >= 500))
                { response.Dispose(); await Task.Delay(TimeSpan.FromMilliseconds(150 * (attempt + 1)), ct); continue; }
                return response;
            }
            catch (HttpRequestException) when (attempt < maxRetries)
            { await Task.Delay(TimeSpan.FromMilliseconds(150 * (attempt + 1)), ct); }
        }
    }
}
