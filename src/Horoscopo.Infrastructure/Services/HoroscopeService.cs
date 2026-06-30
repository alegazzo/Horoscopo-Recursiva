using Horoscopo.Application.Interfaces;
using Horoscopo.Domain.Common;
using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Horoscopo.Infrastructure.Services;

public sealed class HoroscopeService : IHoroscopeService
{
    private readonly IHoroscopeCacheRepository _cacheRepo;
    private readonly IHoroscopeApiClient _apiClient;
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<HoroscopeService> _logger;

    public HoroscopeService(
        IHoroscopeCacheRepository cacheRepo,
        IHoroscopeApiClient apiClient,
        IMemoryCache memoryCache,
        ILogger<HoroscopeService> logger)
    {
        _cacheRepo = cacheRepo;
        _apiClient = apiClient;
        _memoryCache = memoryCache;
        _logger = logger;
    }

    public async Task<Result<string>> GetOrFetchAsync(
        string sign, DateOnly date, string lang, CancellationToken ct = default)
    {
        var cacheKey = $"horoscope:{sign}:{date:yyyy-MM-dd}:{lang}";

        // Level 1: in-process memory cache (fastest)
        if (_memoryCache.TryGetValue(cacheKey, out string? cached) && cached is not null)
        {
            _logger.LogDebug("Horoscope served from memory cache for {Sign} {Date}", sign, date);
            return Result<string>.Success(cached);
        }

        // Level 2: database cache (survives restarts)
        var dbEntry = await _cacheRepo.GetAsync(sign, date, lang, ct);
        if (dbEntry is not null)
        {
            _logger.LogDebug("Horoscope served from DB cache for {Sign} {Date}", sign, date);
            PopulateMemoryCache(cacheKey, dbEntry.Content, date);
            return Result<string>.Success(dbEntry.Content);
        }

        // Level 3: external API call
        _logger.LogInformation("Fetching horoscope from external API for {Sign} {Date}", sign, date);
        var apiResult = await _apiClient.GetHoroscopeAsync(sign, date, lang, ct);
        if (!apiResult.IsSuccess) return apiResult;

        var content = apiResult.Value!;

        // Persist to DB (ignore conflict on concurrent requests)
        try
        {
            await _cacheRepo.SaveAsync(HoroscopeCache.Create(sign, date, lang, content), ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not persist horoscope cache for {Sign} {Date} — likely a concurrent insert", sign, date);
        }

        PopulateMemoryCache(cacheKey, content, date);
        return Result<string>.Success(content);
    }

    private void PopulateMemoryCache(string key, string content, DateOnly date)
    {
        // TTL: entry expires at midnight UTC of the cached day
        var midnight = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var options = new MemoryCacheEntryOptions { AbsoluteExpiration = midnight };
        _memoryCache.Set(key, content, options);
    }
}
