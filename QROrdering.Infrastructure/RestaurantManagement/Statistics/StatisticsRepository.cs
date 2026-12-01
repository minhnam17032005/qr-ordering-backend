using Microsoft.EntityFrameworkCore;
using QROrdering.Application.RestaurantManagement.Statistics.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Statistics.Interfaces;
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.RestaurantManagement.Statistics
{
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly QROrderingDbContext _context;

        public StatisticsRepository(QROrderingDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // CHECK RESTAURANT
        // ============================================================

        public async Task<bool> RestaurantExistsAsync(Guid restaurantId)
        {
            return await _context.Restaurants
                .AsNoTracking()
                .AnyAsync(restaurant =>
                    restaurant.Id == restaurantId);
        }

        // ============================================================
        // GET OVERVIEW
        // ============================================================

        public async Task<StatisticsOverviewResponse> GetOverviewAsync(
            Guid restaurantId,
            DateTime fromDate,
            DateTime toDate)
        {
            var endExclusive = toDate.AddDays(1);

            var result = await _context.Set<RevenueDaily>()
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.RevenueDate >= fromDate &&
                    x.RevenueDate < endExclusive)
                .GroupBy(x => x.RestaurantId)
                .Select(group => new StatisticsOverviewResponse
                {
                    TotalOrders = group.Sum(x => x.TotalOrders),
                    CompletedOrders = group.Sum(x => x.CompletedOrders),
                    CancelledOrders = group.Sum(x => x.CancelledOrders),
                    TotalItemsSold = group.Sum(x => x.TotalItemsSold),
                    TotalRevenue = group.Sum(x => x.TotalRevenue)
                })
                .FirstOrDefaultAsync();

            return result ?? new StatisticsOverviewResponse();
        }

        // ============================================================
        // GET DAILY STATISTICS
        // ============================================================

        public async Task<List<DailyStatisticsResponse>> GetDailyAsync(
            Guid restaurantId,
            DateTime fromDate,
            DateTime toDate)
        {
            var endExclusive = toDate.AddDays(1);

            return await _context.Set<RevenueDaily>()
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.RevenueDate >= fromDate &&
                    x.RevenueDate < endExclusive)
                .OrderBy(x => x.RevenueDate)
                .Select(x => new DailyStatisticsResponse
                {
                    RevenueDate = x.RevenueDate,
                    TotalOrders = x.TotalOrders,
                    CompletedOrders = x.CompletedOrders,
                    CancelledOrders = x.CancelledOrders,
                    TotalItemsSold = x.TotalItemsSold,
                    TotalRevenue = x.TotalRevenue
                })
                .ToListAsync();
        }
    }
}
