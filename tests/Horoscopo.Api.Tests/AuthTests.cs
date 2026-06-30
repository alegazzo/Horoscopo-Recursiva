using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Horoscopo.Api.Tests.Helpers;
using Shouldly;

namespace Horoscopo.Api.Tests;

public sealed class AuthTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ValidData_Returns201WithUserDto()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"valid{id}",
            email = $"valid{id}@test.com",
            birthDate = "1995-03-15",
            password = "Test1234!"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        body.GetProperty("username").GetString().ShouldBe($"valid{id}");
        body.GetProperty("zodiacSign").GetString().ShouldBe("Pisces");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var payload = new
        {
            username = $"dup{id}",
            email = $"dup{id}@test.com",
            birthDate = "1990-07-20",
            password = "Test1234!"
        };

        var first = await _client.PostAsJsonAsync("/api/auth/register", payload);
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Same email, different username
        var second = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"other{id}",
            email = payload.email,
            birthDate = "1990-07-20",
            password = "Test1234!"
        });

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_DuplicateUsername_Returns409()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var payload = new
        {
            username = $"dupuser{id}",
            email = $"first{id}@test.com",
            birthDate = "1990-07-20",
            password = "Test1234!"
        };

        var first = await _client.PostAsJsonAsync("/api/auth/register", payload);
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Same username, different email
        var second = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = payload.username,
            email = $"second{id}@test.com",
            birthDate = "1990-07-20",
            password = "Test1234!"
        });

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithToken()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"logintest{id}",
            email = $"login{id}@test.com",
            birthDate = "1988-11-01",
            password = "Test1234!"
        });

        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = $"login{id}@test.com",
            password = "Test1234!"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var token = body.GetProperty("accessToken").GetString();
        token.ShouldNotBeNullOrEmpty();
        token!.Split('.').Length.ShouldBe(3); // valid JWT structure: header.payload.signature
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = $"wrongpwd{id}",
            email = $"wrongpwd{id}@test.com",
            birthDate = "1992-06-01",
            password = "Test1234!"
        });

        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = $"wrongpwd{id}@test.com",
            password = "WrongPass99!"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_InvalidEmail_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "badrequest",
            email = "not-an-email",
            birthDate = "1990-01-01",
            password = "Test1234!"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
