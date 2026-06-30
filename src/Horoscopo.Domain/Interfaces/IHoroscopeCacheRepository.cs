using Horoscopo.Domain.Entities;

namespace Horoscopo.Domain.Interfaces;

public interface IHoroscopeCacheRepository
{
    Task<HoroscopeCache?> GetAsync(string sign, DateOnly date, string lang, CancellationToken ct = default);
    Task SaveAsync(HoroscopeCache cache, CancellationToken ct = default);
}
