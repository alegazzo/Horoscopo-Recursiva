using Horoscopo.Domain.Entities;
using Horoscopo.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Horoscopo.Infrastructure.Persistence.Repositories;

public sealed class HoroscopeCacheRepository : IHoroscopeCacheRepository
{
    private readonly AppDbContext _context;

    public HoroscopeCacheRepository(AppDbContext context) => _context = context;

    public async Task<HoroscopeCache?> GetAsync(string sign, DateOnly date, string lang, CancellationToken ct = default) =>
        await _context.HoroscopeCache
            .FirstOrDefaultAsync(h => h.Sign == sign && h.Date == date && h.Lang == lang, ct);

    public async Task SaveAsync(HoroscopeCache cache, CancellationToken ct = default)
    {
        _context.HoroscopeCache.Add(cache);
        await _context.SaveChangesAsync(ct);
    }
}
