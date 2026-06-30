using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Horoscopo.Api.Tests;

/// <summary>
/// WebApplicationFactory that swaps SQL Server for EF Core InMemory and replaces
/// the external horoscope API client with a NSubstitute mock.
/// One instance per test class (IClassFixture) → isolated DB + fresh call tracking.
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"IntegrationTestDb_{Guid.NewGuid():N}";

    public IHoroscopeApiClient ApiClientMock { get; } = Substitute.For<IHoroscopeApiClient>();

    public CustomWebApplicationFactory()
    {
        ApiClientMock
            .GetHoroscopeAsync(
                Arg.Any<string>(), Arg.Any<DateOnly>(),
                Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result<string>.Success("Hoy las estrellas te acompañan.")));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            // ── 1. Remove ALL EF Core provider configs for AppDbContext ──────────
            // EF Core 8+ accumulates IDbContextOptionsConfiguration<TContext> entries
            // instead of replacing them, so we must remove via reflection.
            RemoveDbContextRegistrations(services);

            // ── 2. Add InMemory provider ─────────────────────────────────────────
            services.AddDbContext<AppDbContext>(o =>
                o.UseInMemoryDatabase(_dbName));

            // ── 3. Replace typed HTTP client with NSubstitute mock ───────────────
            var apiDescs = services
                .Where(d => d.ServiceType == typeof(IHoroscopeApiClient))
                .ToList();
            foreach (var d in apiDescs) services.Remove(d);
            services.AddSingleton(ApiClientMock);
        });
    }

    private static void RemoveDbContextRegistrations(IServiceCollection services)
    {
        // Remove the concrete options and the context itself
        var directTypes = new[]
        {
            typeof(AppDbContext),
            typeof(DbContextOptions<AppDbContext>),
            typeof(DbContextOptions)
        };

        foreach (var t in directTypes)
        {
            var descs = services.Where(d => d.ServiceType == t).ToList();
            foreach (var d in descs) services.Remove(d);
        }

        // EF Core 8+ stores provider configs as IDbContextOptionsConfiguration<TContext>
        // (internal interface) — find it via reflection and remove all instances.
        var efAssembly = typeof(DbContext).Assembly;
        var configOpenGeneric = efAssembly.GetTypes()
            .FirstOrDefault(t =>
                t.IsInterface &&
                t.IsGenericTypeDefinition &&
                t.Name.StartsWith("IDbContextOptionsConfiguration", StringComparison.Ordinal));

        if (configOpenGeneric != null)
        {
            var configClosed = configOpenGeneric.MakeGenericType(typeof(AppDbContext));
            var configDescs = services.Where(d => d.ServiceType == configClosed).ToList();
            foreach (var d in configDescs) services.Remove(d);
        }
    }
}
