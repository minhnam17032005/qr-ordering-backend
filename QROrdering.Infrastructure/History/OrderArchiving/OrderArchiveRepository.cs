using Microsoft.EntityFrameworkCore;
using QROrdering.Application.History.OrderArchiving.Interfaces;
using QROrdering.Application.History.OrderArchiving.Models;
using QROrdering.Domain.Entities.History;
using QROrdering.Domain.Entities.Ordering;
using QROrdering.Domain.Enums;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.History.OrderArchiving
{
    public class OrderArchiveRepository : IOrderArchiveRepository
    {
        private readonly QROrderingDbContext _context;

        public OrderArchiveRepository(QROrderingDbContext context)
        {
            _context = context;
        }

        public async Task<List<OrderArchiveCandidate>> GetEligibleSessionsAsync(
            DateTime cutoffDate,
            int batchSize)
        {
            return await _context.CustomerSessions
                .AsNoTracking()
                .Where(s =>
                    s.Status == CustomerSessionStatus.Completed &&
                    s.EndedAt.HasValue &&
                    s.EndedAt.Value <= cutoffDate &&

                    s.Payments.Any(p =>
                        p.Status == PaymentStatus.Completed) &&

                    !s.Payments.Any(p =>
                        p.Status == PaymentStatus.Pending) &&

                    s.Orders.Any() &&

                    !s.Orders.Any(o =>
                        o.Status != OrderStatus.Completed &&
                        o.Status != OrderStatus.Cancelled ||

                        o.OrderItems.Any(i =>
                            i.Status != OrderItemStatus.Completed &&
                            i.Status != OrderItemStatus.Cancelled)))
                .OrderBy(s => s.EndedAt)
                .ThenBy(s => s.Id)
                .Take(batchSize)
                .Select(s => new OrderArchiveCandidate
                {
                    RestaurantId = s.RestaurantId,
                    CustomerSessionId = s.Id
                })
                .ToListAsync();
        }

        public async Task<bool> IsSessionEligibleAsync(
            Guid restaurantId,
            Guid sessionId,
            DateTime cutoffDate)
        {
            return await _context.CustomerSessions
                .AnyAsync(s =>
                    s.RestaurantId == restaurantId &&
                    s.Id == sessionId &&
                    s.Status == CustomerSessionStatus.Completed &&
                    s.EndedAt.HasValue &&
                    s.EndedAt.Value <= cutoffDate &&

                    s.Payments.Any(p =>
                        p.Status == PaymentStatus.Completed) &&

                    !s.Payments.Any(p =>
                        p.Status == PaymentStatus.Pending) &&

                    s.Orders.Any() &&

                    !s.Orders.Any(o =>
                        (o.Status != OrderStatus.Completed &&
                         o.Status != OrderStatus.Cancelled) ||

                        o.OrderItems.Any(i =>
                            i.Status != OrderItemStatus.Completed &&
                            i.Status != OrderItemStatus.Cancelled)));
        }

        public async Task<int> GetTableNumberAsync(
            Guid restaurantId,
            Guid sessionId)
        {
            return await _context.CustomerSessions
                .Where(s =>
                    s.RestaurantId == restaurantId &&
                    s.Id == sessionId)
                .Select(s => s.RestaurantTable.TableNumber)
                .FirstAsync();
        }

        public async Task<List<Order>> GetOrdersWithItemsAsync(
            Guid restaurantId,
            Guid sessionId)
        {
            return await _context.Orders
                .Where(o =>
                    o.RestaurantId == restaurantId &&
                    o.CustomerSessionId == sessionId)
                .Include(o => o.OrderItems)
                .OrderBy(o => o.CreatedAt)
                .ThenBy(o => o.Id)
                .ToListAsync();
        }

        public async Task<HashSet<Guid>> GetExistingOrderIdsAsync(
            Guid restaurantId,
            List<Guid> orderIds)
        {
            if (orderIds.Count == 0)
            {
                return [];
            }

            var existingIds = await _context.OrderHistories
                .AsNoTracking()
                .Where(h =>
                    h.RestaurantId == restaurantId &&
                    orderIds.Contains(h.OrderId))
                .Select(h => h.OrderId)
                .ToListAsync();

            return existingIds.ToHashSet();
        }

        public void AddOrderHistories(
            IEnumerable<OrderHistory> histories)
        {
            _context.OrderHistories.AddRange(histories);
        }

        public void DeleteOrders(IEnumerable<Order> orders)
        {
            var orderList = orders.ToList();

            var orderItems = orderList
                .SelectMany(o => o.OrderItems)
                .ToList();

            _context.OrderItems.RemoveRange(orderItems);
            _context.Orders.RemoveRange(orderList);
        }
    }
}