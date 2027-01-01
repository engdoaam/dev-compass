using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DevCompass.EP08;

public sealed class AiClient(HttpClient httpClient) : IAiService
{
    public async Task<string> SuggestReplyAsync(
        AiRequest request, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "demo/respond")
        {
            Content = JsonContent.Create(request)
        };
        using var response = await httpClient.SendAsync(httpRequest, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var message = response.StatusCode switch
            {
                HttpStatusCode.ServiceUnavailable => "Service unavailable; please try again later.",
                HttpStatusCode.TooManyRequests => "Rate limited; please try again later.",
                _ => $"AI service returned HTTP {(int)response.StatusCode}."
            };
            throw new AiServiceException(message);
        }

        AiReply? reply;
        try
        {
            reply = await response.Content.ReadFromJsonAsync<AiReply>(
                cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            throw new AiServiceException("AI service returned an invalid reply.");
        }

        if (string.IsNullOrWhiteSpace(reply?.Text))
            throw new AiServiceException("AI service returned an invalid reply.");

        return reply.Text;
    }
}

public sealed class AiServiceException(string message) : Exception(message);
