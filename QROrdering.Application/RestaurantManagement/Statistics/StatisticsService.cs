using QROrdering.Application.Exceptions;
using QROrdering.Application.RestaurantManagement.Statistics.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Statistics.Interfaces;
namespace QROrdering.Application.RestaurantManagement.Statistics
{
    public class StatisticsService : IStatisticsService
    {
        private const int DefaultPeriodDays = 30;
        private const int MaxPeriodDays = 366;

        private readonly IStatisticsRepository _statisticsRepository;

        public StatisticsService(
            IStatisticsRepository statisticsRepository)
        {
            _statisticsRepository = statisticsRepository;
        }

        // ============================================================
        // GET OVERVIEW
        // ============================================================

        public async Task<StatisticsOverviewResponse> GetOverviewAsync(
            Guid restaurantId,
            DateTime? fromDate,
            DateTime? toDate)
        {
            ValidateRestaurantId(restaurantId);

            var restaurantExists =
                await _statisticsRepository.RestaurantExistsAsync(
                    restaurantId);

            if (!restaurantExists)
                throw new NotFoundException("Không tìm thấy nhà hàng.");

            var (startDate, endDate) =
                NormalizeDateRange(fromDate, toDate);

            return await _statisticsRepository.GetOverviewAsync(
                restaurantId,
                startDate,
                endDate);
        }

        // ============================================================
        // GET DAILY STATISTICS
        // ============================================================

        public async Task<List<DailyStatisticsResponse>> GetDailyAsync(
            Guid restaurantId,
            DateTime? fromDate,
            DateTime? toDate)
        {
            ValidateRestaurantId(restaurantId);

            var restaurantExists =
                await _statisticsRepository.RestaurantExistsAsync(
                    restaurantId);

            if (!restaurantExists)
                throw new NotFoundException("Không tìm thấy nhà hàng.");

            var (startDate, endDate) =
                NormalizeDateRange(fromDate, toDate);

            var dailyStatistics =
                await _statisticsRepository.GetDailyAsync(
                    restaurantId,
                    startDate,
                    endDate);

            // Fill missing dates with zero values for chart display.
            var statisticsByDate = dailyStatistics.ToDictionary(
                x => x.RevenueDate.Date);

            var result = new List<DailyStatisticsResponse>();

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                if (statisticsByDate.TryGetValue(date, out var statistics))
                {
                    result.Add(statistics);
                }
                else
                {
                    result.Add(new DailyStatisticsResponse
                    {
                        RevenueDate = date,
                        TotalOrders = 0,
                        CompletedOrders = 0,
                        CancelledOrders = 0,
                        TotalItemsSold = 0,
                        TotalRevenue = 0
                    });
                }
            }

            return result;
        }

        // ============================================================
        // VALIDATION
        // ============================================================

        private static void ValidateRestaurantId(Guid restaurantId)
        {
            if (restaurantId == Guid.Empty)
                throw new BadRequestException(
                    "RestaurantId không hợp lệ.");
        }

        private static (DateTime StartDate, DateTime EndDate)
            NormalizeDateRange(
                DateTime? fromDate,
                DateTime? toDate)
        {
            // Use UTC calendar dates consistently with the daily
            // statistics generation process.
            var today = DateTime.UtcNow.Date;

            var endDate = toDate?.Date ?? today;

            var startDate = fromDate?.Date
                ?? endDate.AddDays(-(DefaultPeriodDays - 1));

            if (startDate > endDate)
                throw new BadRequestException(
                    "Ngày bắt đầu không được lớn hơn ngày kết thúc.");

            var periodDays = (endDate - startDate).Days + 1;

            if (periodDays > MaxPeriodDays)
                throw new BadRequestException(
                    "Khoảng thời gian thống kê không được vượt quá 366 ngày.");

            return (startDate, endDate);
        }
    }
}
