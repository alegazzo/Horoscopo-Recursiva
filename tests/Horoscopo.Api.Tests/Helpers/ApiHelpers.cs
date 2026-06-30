using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Horoscopo.Api.Tests.Helpers;

internal static class ApiHelpers
{
    private static readonly JsonSerializerOptions JsonOpts =
        new() { PropertyNameCaseInsensitive = true };

    /// <summary>Register a user and return the JWT token.</summary>
    internal static async Task<string> RegisterAndLoginAsync(
        HttpClient client,
        string? username = null,
        string? email = null,
        string birthDate = "1990-08-15",
        string password = "Test1234!")
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var regPayload = new
        {
            username = username ?? $"user{id}",
            email = email ?? $"user{id}@test.com",
            birthDate,
            password
        };

        var regResp = await client.PostAsJsonAsync("/api/auth/register", regPayload);
        regResp.EnsureSuccessStatusCode();

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = regPayload.email,
            password = regPayload.password
        });
        loginResp.EnsureSuccessStatusCode();

        var body = await loginResp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        return body.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("Token not found in login response.");
    }

    /// <summary>Clone the factory's default client and attach a Bearer token.</summary>
    internal static HttpClient WithToken(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
