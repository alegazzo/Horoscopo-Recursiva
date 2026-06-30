using Horoscopo.Domain.Common;

namespace Horoscopo.Application.Interfaces;

public interface IHoroscopeApiClient
{
    Task<Result<string>> GetHoroscopeAsync(string sign, DateOnly date, string lang, CancellationToken ct = default);
}
