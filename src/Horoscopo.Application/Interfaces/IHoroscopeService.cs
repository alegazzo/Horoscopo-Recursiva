using Horoscopo.Domain.Common;

namespace Horoscopo.Application.Interfaces;

public interface IHoroscopeService
{
    Task<Result<string>> GetOrFetchAsync(string sign, DateOnly date, string lang, CancellationToken ct = default);
}
