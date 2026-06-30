using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Horoscopo.Api.Tests.Helpers;
using Shouldly;

namespace Horoscopo.Api.Tests;

public sealed class ProfileTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private static readonly JsonSerializerOptions JsonOpts =
        new() { PropertyNameCaseInsensitive = true };

    public ProfileTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetProfile_Authenticated_Returns200WithUserData()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var token = await ApiHelpers.RegisterAndLoginAsync(
            _client, username: $"profget{id}", email: $"profget{id}@test.com", birthDate: "1987-04-25");

        var authed = _factory.CreateClient().WithToken(token);

        var response = await authed.GetAsync("/api/profile");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        body.GetProperty("email").GetString().ShouldBe($"profget{id}@test.com");
        body.GetProperty("zodiacSign").GetString().ShouldBe("Taurus");
        body.GetProperty("birthDate").GetString().ShouldBe("1987-04-25");
    }

    [Fact]
    public async Task GetProfile_Unauthenticated_Returns401()
    {
        var response = await _client.GetAsync("/api/profile");
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateProfile_ValidEmailChange_Returns200WithNewEmail()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var token = await ApiHelpers.RegisterAndLoginAsync(
            _client, username: $"profupd{id}", email: $"profupd{id}@test.com", birthDate: "1992-01-10");

        var authed = _factory.CreateClient().WithToken(token);

        var response = await authed.PutAsJsonAsync("/api/profile", new
        {
            email = $"updated{id}@test.com",
            birthDate = "1992-01-10"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        body.GetProperty("email").GetString().ShouldBe($"updated{id}@test.com");
    }

    [Fact]
    public async Task UpdateProfile_SendingUsernameInBody_UsernameRemainsUnchanged()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var originalUsername = $"immutable{id}";

        var token = await ApiHelpers.RegisterAndLoginAsync(
            _client, username: originalUsername, email: $"immutable{id}@test.com", birthDate: "1995-06-20");

        var authed = _factory.CreateClient().WithToken(token);

        // Send an unknown 'username' field — UpdateProfileRequest has no Username property,
        // so the serializer ignores it and the domain never receives it.
        var response = await authed.PutAsJsonAsync("/api/profile", new
        {
            username = "hacker_override",
            email = $"immutable{id}@test.com",
            birthDate = "1995-06-20"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        body.GetProperty("username").GetString().ShouldBe(originalUsername);
    }

    [Fact]
    public async Task UpdateProfile_BirthDateChange_RecalculatesZodiacSign()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        // Start as Capricorn (Jan 10)
        var token = await ApiHelpers.RegisterAndLoginAsync(
            _client, username: $"zodupd{id}", email: $"zodupd{id}@test.com", birthDate: "1990-01-10");

        var authed = _factory.CreateClient().WithToken(token);

        // Change to Aries birth date
        var response = await authed.PutAsJsonAsync("/api/profile", new
        {
            email = $"zodupd{id}@test.com",
            birthDate = "1990-04-01"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        body.GetProperty("zodiacSign").GetString().ShouldBe("Aries");
    }
}
