using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Horoscopo.Infrastructure.ExternalApis;

public sealed class NewAstroApiClient : IHoroscopeApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<NewAstroApiClient> _logger;

    public NewAstroApiClient(HttpClient httpClient, ILogger<NewAstroApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<string>> GetHoroscopeAsync(
        string sign, DateOnly date, string lang, CancellationToken ct = default)
    {
        try
        {
            var payload = new
            {
                sign,
                date = date.ToString("yyyy-MM-dd"),
                lang
            };

            // Use explicit Content-Type without charset — vercel API rejects "application/json; charset=utf-8"
            var body = JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(body, Encoding.UTF8);
            httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            var response = await _httpClient.PostAsync(string.Empty, httpContent, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Horoscope API returned {StatusCode} for {Sign}", response.StatusCode, sign);
                return Result<string>.Failure($"Horoscope service returned {(int)response.StatusCode}.");
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);

            if (json.TryGetProperty("horoscope", out var horoscopeElement))
            {
                var content = horoscopeElement.GetString();
                if (!string.IsNullOrWhiteSpace(content))
                    return Result<string>.Success(content);
            }

            _logger.LogWarning("Horoscope API response missing 'horoscope' field for {Sign}", sign);
            return Result<string>.Failure("Horoscope content not available for this sign.");
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Horoscope API request timed out for {Sign}", sign);
            return Result<string>.Failure("Horoscope service timed out. Please try again.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error calling horoscope API for {Sign}", sign);
            return Result<string>.Failure("Could not reach horoscope service.");
        }
    }
}
