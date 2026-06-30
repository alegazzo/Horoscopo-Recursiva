using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Horoscopo.Api.Tests.Helpers;
using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using NSubstitute;
using Shouldly;

namespace Horoscopo.Api.Tests;

public sealed class DashboardTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly IHoroscopeApiClient _apiMock;

    private static readonly JsonSerializerOptions JsonOpts =
        new() { PropertyNameCaseInsensitive = true };

    public DashboardTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _apiMock = factory.ApiClientMock;
    }

    [Fact]
    public async Task GetDashboard_Unauthenticated_Returns401()
    {
        var response = await _client.GetAsync("/api/dashboard");
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetDashboard_Authenticated_Returns200WithExpectedFields()
    {
        // Leo: born August 15 (July 23 – Aug 22)
        var token = await ApiHelpers.RegisterAndLoginAsync(_client, birthDate: "1990-08-15");
        var authed = _factory.CreateClient().WithToken(token);

        var response = await authed.GetAsync("/api/dashboard");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        body.GetProperty("zodiacSign").GetString().ShouldBe("Leo");
        body.GetProperty("horoscope").GetString().ShouldNotBeNullOrEmpty();
        body.GetProperty("daysUntilBirthday").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
        body.GetProperty("username").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetDashboard_BirthdayToday_ReturnsDaysUntilBirthdayZero()
    {
        // Use today's month/day so daysUntilBirthday == 0
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var birthDate = $"1985-{today.Month:D2}-{today.Day:D2}";

        var token = await ApiHelpers.RegisterAndLoginAsync(_client, birthDate: birthDate);
        var authed = _factory.CreateClient().WithToken(token);

        var response = await authed.GetAsync("/api/dashboard");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        body.GetProperty("daysUntilBirthday").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task GetDashboard_SecondIdenticalRequest_DoesNotCallExternalApiAgain()
    {
        // Virgo: born September 5 (Aug 23 – Sep 22) — unique sign for this test
        var token = await ApiHelpers.RegisterAndLoginAsync(_client, birthDate: "1993-09-05");
        var authed = _factory.CreateClient().WithToken(token);

        // Reset call counter so previous tests in this class don't interfere
        _apiMock.ClearReceivedCalls();

        // First request: memory cache miss → DB cache miss → calls API client
        var r1 = await authed.GetAsync("/api/dashboard");
        r1.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Second request: served from IMemoryCache — must NOT call API client again
        var r2 = await authed.GetAsync("/api/dashboard");
        r2.StatusCode.ShouldBe(HttpStatusCode.OK);

        // The API client must have been called exactly once across both requests
        // _ = discards the Task returned by the async mock method (NSubstitute Received pattern)
        _ = _apiMock.Received(1).GetHoroscopeAsync(
            Arg.Any<string>(), Arg.Any<DateOnly>(),
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
