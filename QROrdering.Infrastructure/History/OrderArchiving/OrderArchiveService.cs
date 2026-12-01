
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QROrdering.Application.Common.Configurations;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.History.OrderArchiving.Interfaces;
using QROrdering.Application.Ordering.CustomerSessions.Interfaces;
using QROrdering.Domain.Entities.History;
using QROrdering.Domain.Entities.Ordering;

namespace QROrdering.Infrastructure.History.OrderArchiving
{
    public class OrderArchiveService : IOrderArchiveService
    {
        private readonly IOrderArchiveRepository _archiveRepository;
        private readonly ICustomerSessionRepository _customerSessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly OrderHistoryArchiveSettings _settings;
        private readonly ILogger<OrderArchiveService> _logger;

        public OrderArchiveService(
            IOrderArchiveRepository archiveRepository,
            ICustomerSessionRepository customerSessionRepository,
            IUnitOfWork unitOfWork,
            IOptions<OrderHistoryArchiveSettings> settings,
            ILogger<OrderArchiveService> logger)
        {
            _archiveRepository = archiveRepository;
            _customerSessionRepository = customerSessionRepository;
            _unitOfWork = unitOfWork;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task ArchiveEligibleSessionsAsync(
            CancellationToken cancellationToken = default)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation(
                    "Order history archive is disabled.");

                return;
            }

            var cutoffDate = DateTime.UtcNow.AddDays(
                -_settings.RetentionDays);

            var candidates = await _archiveRepository.GetEligibleSessionsAsync(
                cutoffDate,
                _settings.BatchSize);

            if (candidates.Count == 0)
            {
                _logger.LogInformation(
                    "No eligible customer sessions found for archiving.");

                return;
            }

            _logger.LogInformation(
                "Found {Count} customer sessions eligible for archiving.",
                candidates.Count);

            var archivedCount = 0;
            var failedCount = 0;

            foreach (var candidate in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var archived = await ArchiveSessionAsync(
                        candidate.RestaurantId,
                        candidate.CustomerSessionId,
                        cutoffDate);

                    if (archived)
                    {
                        archivedCount++;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    failedCount++;

                    _logger.LogError(
                        ex,
                        "Failed to archive CustomerSession {SessionId} " +
                        "for Restaurant {RestaurantId}.",
                        candidate.CustomerSessionId,
                        candidate.RestaurantId);
                }
            }

            _logger.LogInformation(
                "Order history archive completed. " +
                "Archived: {ArchivedCount}, Failed: {FailedCount}.",
                archivedCount,
                failedCount);
        }

        private async Task<bool> ArchiveSessionAsync(
            Guid restaurantId,
            Guid sessionId,
            DateTime cutoffDate)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                // Lock CustomerSession trước khi kiểm tra lại điều kiện.
                var session = await _customerSessionRepository
                    .GetByIdForUpdateAsync(restaurantId, sessionId);

                if (session == null)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                // Kiểm tra lại eligibility sau khi đã lấy lock.
                var isEligible = await _archiveRepository
                    .IsSessionEligibleAsync(
                        restaurantId,
                        sessionId,
                        cutoffDate);

                if (!isEligible)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                var orders = await _archiveRepository
                    .GetOrdersWithItemsAsync(
                        restaurantId,
                        sessionId);

                if (orders.Count == 0)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                var tableNumber = await _archiveRepository
                    .GetTableNumberAsync(
                        restaurantId,
                        sessionId);

                var orderIds = orders
                    .Select(o => o.Id)
                    .ToList();

                // Kiểm tra các Order đã được archive trước đó.
                var existingOrderIds = await _archiveRepository
                    .GetExistingOrderIdsAsync(
                        restaurantId,
                        orderIds);

                var newHistories = orders
                    .Where(o => !existingOrderIds.Contains(o.Id))
                    .Select(o => CreateOrderHistory(
                        o,
                        restaurantId,
                        tableNumber))
                    .ToList();

                if (newHistories.Count > 0)
                {
                    _archiveRepository.AddOrderHistories(newHistories);
                }

                // Repository xóa OrderItems trước Orders.
                _archiveRepository.DeleteOrders(orders);

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "Archived CustomerSession {SessionId}. " +
                    "Orders: {OrderCount}, New histories: {HistoryCount}.",
                    sessionId,
                    orders.Count,
                    newHistories.Count);

                return true;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        private static OrderHistory CreateOrderHistory(
            Order order,
            Guid restaurantId,
            int tableNumber)
        {
            return new OrderHistory
            {
                RestaurantId = restaurantId,
                OrderId = order.Id,
                OrderCode = order.OrderCode,
                TableNumber = tableNumber,
                OrderStatus = order.Status,
                TotalAmount = order.TotalAmount,
                OrderCreatedAt = order.CreatedAt,
                Note = order.Note,

                OrderItemHistories = order.OrderItems
                    .Select(item => new OrderItemHistory
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Note = item.Note,
                        Status = item.Status
                    })
                    .ToList()
            };
        }
    }
}
