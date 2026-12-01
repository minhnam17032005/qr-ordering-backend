using QROrdering.Application.History.OrderArchiving.Models;
using QROrdering.Domain.Entities.History;
using QROrdering.Domain.Entities.Ordering;

namespace QROrdering.Application.History.OrderArchiving.Interfaces
{
    public interface IOrderArchiveRepository
    {
        Task<List<OrderArchiveCandidate>> GetEligibleSessionsAsync(
            DateTime cutoffDate,
            int batchSize);

        Task<bool> IsSessionEligibleAsync(
            Guid restaurantId,
            Guid sessionId,
            DateTime cutoffDate);

        Task<int> GetTableNumberAsync(
            Guid restaurantId,
            Guid sessionId);

        Task<List<Order>> GetOrdersWithItemsAsync(
            Guid restaurantId,
            Guid sessionId);

        Task<HashSet<Guid>> GetExistingOrderIdsAsync(
            Guid restaurantId,
            List<Guid> orderIds);

        void AddOrderHistories(
            IEnumerable<OrderHistory> histories);

        void DeleteOrders(
            IEnumerable<Order> orders);
    }
}