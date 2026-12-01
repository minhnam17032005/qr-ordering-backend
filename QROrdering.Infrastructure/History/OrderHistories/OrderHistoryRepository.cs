
using Microsoft.EntityFrameworkCore;
using QROrdering.Application.History.OrderHistories.DTOs.Requests;
using QROrdering.Application.History.OrderHistories.DTOs.Responses;
using QROrdering.Application.History.OrderHistories.Interfaces;
using QROrdering.Domain.Entities.History;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.History.OrderHistories
{
    public class OrderHistoryRepository : IOrderHistoryRepository
    {
        private readonly QROrderingDbContext _context;

        public OrderHistoryRepository(QROrderingDbContext context)
        {
            _context = context;
        }

        public async Task<bool> RestaurantExistsAsync(Guid restaurantId)
        {
            return await _context.Restaurants
                .AnyAsync(x => x.Id == restaurantId);
        }

        public async Task<int> CountByRestaurantAsync(
            Guid restaurantId,
            OrderHistoryPagedRequest request)
        {
            var query = BuildQuery(restaurantId, request);

            return await query.CountAsync();
        }

        public async Task<List<OrderHistoryListResponse>> GetPagedByRestaurantAsync(
            Guid restaurantId,
            OrderHistoryPagedRequest request)
        {
            var query = BuildQuery(restaurantId, request);

            query = ApplySorting(query, request);

            var skip = (long)(request.Page - 1) * request.PageSize;

            if (skip > int.MaxValue)
            {
                return [];
            }

            return await query
                .Skip((int)skip)
                .Take(request.PageSize)
                .Select(x => new OrderHistoryListResponse
                {
                    OrderId = x.OrderId,
                    OrderCode = x.OrderCode,
                    TableNumber = x.TableNumber,
                    OrderStatus = x.OrderStatus,
                    TotalAmount = x.TotalAmount,
                    OrderCreatedAt = x.OrderCreatedAt,
                    ItemCount = x.OrderItemHistories.Count()
                })
                .ToListAsync();
        }

        public async Task<OrderHistoryDetailResponse?> GetByOrderIdInRestaurantAsync(
            Guid restaurantId,
            Guid orderId)
        {
            return await _context.OrderHistories
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.OrderId == orderId)
                .Select(x => new OrderHistoryDetailResponse
                {
                    OrderId = x.OrderId,
                    OrderCode = x.OrderCode,
                    TableNumber = x.TableNumber,
                    OrderStatus = x.OrderStatus,
                    TotalAmount = x.TotalAmount,
                    OrderCreatedAt = x.OrderCreatedAt,
                    Note = x.Note,

                    Items = x.OrderItemHistories
                        .OrderBy(i => i.CreatedAt)
                        .ThenBy(i => i.Id)
                        .Select(i => new OrderItemHistoryResponse
                        {
                            ProductId = i.ProductId,
                            ProductName = i.ProductName,
                            Quantity = i.Quantity,
                            UnitPrice = i.UnitPrice,
                            Note = i.Note,
                            Status = i.Status
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
        }

        // ============================================================
        // PRIVATE QUERY METHODS
        // ============================================================

        private IQueryable<OrderHistory> BuildQuery(
            Guid restaurantId,
            OrderHistoryPagedRequest request)
        {
            var query = _context.OrderHistories
                .AsNoTracking()
                .Where(x => x.RestaurantId == restaurantId);

            // Search by order code
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var search = request.Search.Trim();

                query = query.Where(x =>
                    x.OrderCode.Contains(search));
            }

            // Filter by order status
            if (request.Status.HasValue)
            {
                query = query.Where(x =>
                    x.OrderStatus == request.Status.Value);
            }

            // Filter from date (inclusive)
            if (request.FromDate.HasValue)
            {
                var fromDate = request.FromDate.Value.Date;

                query = query.Where(x =>
                    x.OrderCreatedAt >= fromDate);
            }

            // Filter to date (inclusive)
            // Convert to exclusive upper bound for SQL query
            if (request.ToDate.HasValue)
            {
                var toDateExclusive = request.ToDate.Value.Date.AddDays(1);

                query = query.Where(x =>
                    x.OrderCreatedAt < toDateExclusive);
            }

            return query;
        }


        private static IOrderedQueryable<OrderHistory> ApplySorting(
            IQueryable<OrderHistory> query,
            OrderHistoryPagedRequest request)
        {
            var sortBy = request.SortBy?.Trim().ToLowerInvariant();
            var descending = request.SortDescending;

            IOrderedQueryable<OrderHistory> orderedQuery = sortBy switch
            {
                "ordercode" => descending
                    ? query.OrderByDescending(x => x.OrderCode)
                    : query.OrderBy(x => x.OrderCode),

                "tablenumber" => descending
                    ? query.OrderByDescending(x => x.TableNumber)
                    : query.OrderBy(x => x.TableNumber),

                "orderstatus" => descending
                    ? query.OrderByDescending(x => x.OrderStatus)
                    : query.OrderBy(x => x.OrderStatus),

                "totalamount" => descending
                    ? query.OrderByDescending(x => x.TotalAmount)
                    : query.OrderBy(x => x.TotalAmount),

                "ordercreatedat" => descending
                    ? query.OrderByDescending(x => x.OrderCreatedAt)
                    : query.OrderBy(x => x.OrderCreatedAt),

                _ => query.OrderByDescending(x => x.OrderCreatedAt)
            };

            return orderedQuery.ThenBy(x => x.OrderId);
        }
    }
}
