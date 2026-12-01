
using Microsoft.Extensions.Logging;
using QROrdering.Application.History.OrderArchiving.Interfaces;

namespace QROrdering.Infrastructure.BackgroundJobs
{
    public class OrderHistoryArchiveJob
    {
        private readonly IOrderArchiveService _orderArchiveService;
        private readonly ILogger<OrderHistoryArchiveJob> _logger;

        public OrderHistoryArchiveJob(
            IOrderArchiveService orderArchiveService,
            ILogger<OrderHistoryArchiveJob> logger)
        {
            _orderArchiveService = orderArchiveService;
            _logger = logger;
        }

        public async Task ExecuteAsync()
        {
            _logger.LogInformation(
                "Order history archive job started.");

            try
            {
                await _orderArchiveService.ArchiveEligibleSessionsAsync();

                _logger.LogInformation(
                    "Order history archive job completed.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Order history archive job failed.");

                throw;
            }
        }
    }
}
