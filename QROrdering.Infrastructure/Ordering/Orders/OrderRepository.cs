using Microsoft.EntityFrameworkCore;
using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Ordering.Orders.DTOs.Responses;
using QROrdering.Application.Ordering.Orders.Interfaces;
using QROrdering.Domain.Entities.Ordering;
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Domain.Enums;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.Ordering.Orders
{
    public class OrderRepository : IOrderRepository
    {
        private readonly QROrderingDbContext _context;

        public OrderRepository(QROrderingDbContext context)
        {
            _context = context;
        }

        public async Task<bool> RestaurantExistsAsync(Guid restaurantId)
        {
            return await _context.Restaurants
                .AnyAsync(x => x.Id == restaurantId);
        }

        public async Task<int> CountCustomerOrdersAsync(
            Guid customerSessionId)
        {
            return await _context.Orders
                .CountAsync(x => x.CustomerSessionId == customerSessionId);
        }

        public async Task<List<OrderListResponse>> GetCustomerOrdersPagedAsync(
        Guid customerSessionId,
        PagedRequest request)
        {
            var query = _context.Orders
                .AsNoTracking()
                .Where(x => x.CustomerSessionId == customerSessionId)
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id);

            var skip = (long)(request.Page - 1) * request.PageSize;

            if (skip > int.MaxValue)
            {
                return [];
            }

            var orders = await query
                .Skip((int)skip)
                .Take(request.PageSize)
                .Select(x => new
                {
                    x.Id,
                    x.OrderCode,
                    TableNumber = x.CustomerSession.RestaurantTable.TableNumber,
                    x.Status,
                    x.TotalAmount,
                    ItemCount = x.OrderItems.Count,
                    x.CreatedAt
                })
                .ToListAsync();

            return orders.Select(x => new OrderListResponse
            {
                Id = x.Id,
                OrderCode = x.OrderCode,
                TableNumber = x.TableNumber,
                Status = x.Status.ToString(),
                TotalAmount = x.TotalAmount,
                ItemCount = x.ItemCount,
                CreatedAt = x.CreatedAt
            }).ToList();
        }

        public async Task<OrderDetailResponse?> GetCustomerOrderByIdAsync(
            Guid customerSessionId,
            Guid orderId)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Where(x =>
                    x.CustomerSessionId == customerSessionId &&
                    x.Id == orderId)
                .Select(x => new
                {
                    x.Id,
                    x.RestaurantId,
                    x.CustomerSessionId,
                    x.OrderCode,
                    TableNumber = x.CustomerSession.RestaurantTable.TableNumber,
                    x.Status,
                    x.Note,
                    x.TotalAmount,
                    x.CreatedAt,
                    x.UpdatedAt,

                    Items = x.OrderItems
                        .OrderBy(i => i.CreatedAt)
                        .Select(i => new
                        {
                            i.Id,
                            i.ProductId,
                            i.ProductName,
                            i.Quantity,
                            i.UnitPrice,
                            i.Note,
                            i.Status
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return null;
            }

            return new OrderDetailResponse
            {
                Id = order.Id,
                RestaurantId = order.RestaurantId,
                CustomerSessionId = order.CustomerSessionId,
                OrderCode = order.OrderCode,
                TableNumber = order.TableNumber,
                Status = order.Status.ToString(),
                Note = order.Note,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,

                Items = order.Items.Select(i => new OrderItemResponse
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.UnitPrice * i.Quantity,
                    Note = i.Note,
                    Status = i.Status.ToString()
                }).ToList()
            };
        }

        public async Task<int> CountRestaurantOrdersAsync(
            Guid restaurantId,
            OrderStatus? status)
        {
            var query = _context.Orders
                .Where(x => x.RestaurantId == restaurantId);

            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

            return await query.CountAsync();
        }

        public async Task<List<OrderListResponse>> GetRestaurantOrdersPagedAsync(
            Guid restaurantId,
            OrderStatus? status,
            PagedRequest request)
        {
            var query = _context.Orders
                .AsNoTracking()
                .Where(x => x.RestaurantId == restaurantId);

            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

            var skip = (long)(request.Page - 1) * request.PageSize;

            if (skip > int.MaxValue)
            {
                return [];
            }

            var orders = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Skip((int)skip)
                .Take(request.PageSize)
                .Select(x => new
                {
                    x.Id,
                    x.OrderCode,
                    TableNumber = x.CustomerSession.RestaurantTable.TableNumber,
                    x.Status,
                    x.TotalAmount,
                    ItemCount = x.OrderItems.Count,
                    x.CreatedAt
                })
                .ToListAsync();

            return orders.Select(x => new OrderListResponse
            {
                Id = x.Id,
                OrderCode = x.OrderCode,
                TableNumber = x.TableNumber,
                Status = x.Status.ToString(),
                TotalAmount = x.TotalAmount,
                ItemCount = x.ItemCount,
                CreatedAt = x.CreatedAt
            }).ToList();
        }

        public async Task<OrderDetailResponse?> GetRestaurantOrderByIdAsync(
            Guid restaurantId,
            Guid orderId)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == orderId)
                .Select(x => new
                {
                    x.Id,
                    x.RestaurantId,
                    x.CustomerSessionId,
                    x.OrderCode,
                    TableNumber = x.CustomerSession.RestaurantTable.TableNumber,
                    x.Status,
                    x.Note,
                    x.TotalAmount,
                    x.CreatedAt,
                    x.UpdatedAt,

                    Items = x.OrderItems
                        .OrderBy(i => i.CreatedAt)
                        .Select(i => new
                        {
                            i.Id,
                            i.ProductId,
                            i.ProductName,
                            i.Quantity,
                            i.UnitPrice,
                            i.Note,
                            i.Status
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return null;
            }

            return new OrderDetailResponse
            {
                Id = order.Id,
                RestaurantId = order.RestaurantId,
                CustomerSessionId = order.CustomerSessionId,
                OrderCode = order.OrderCode,
                TableNumber = order.TableNumber,
                Status = order.Status.ToString(),
                Note = order.Note,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,

                Items = order.Items.Select(i => new OrderItemResponse
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.UnitPrice * i.Quantity,
                    Note = i.Note,
                    Status = i.Status.ToString()
                }).ToList()
            };
        }

        public async Task<List<Product>> GetActiveProductsForOrderAsync(
            Guid restaurantId,
            List<Guid> productIds)
        {
            return await _context.Products
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.IsActive &&
                    productIds.Contains(x.Id))
                .ToListAsync();
        }

        public async Task<Order?> GetOrderEntityByIdAsync(
            Guid restaurantId,
            Guid orderId)
        {
            return await _context.Orders
                .Include(x => x.OrderItems)
                .FirstOrDefaultAsync(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == orderId);
        }

        public async Task<OrderItem?> GetOrderItemWithOrderAsync(
            Guid restaurantId,
            Guid orderItemId)
        {
            return await _context.OrderItems
                .Include(x => x.Order)
                    .ThenInclude(x => x.OrderItems)
                .FirstOrDefaultAsync(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == orderItemId);
        }

        public Task AddAsync(Order order)
        {
            _context.Orders.Add(order);
            return Task.CompletedTask;
        }

        public async Task<Guid?> GetOrderSessionIdAsync(
            Guid restaurantId,
            Guid orderId)
        {
            return await _context.Orders
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == orderId)
                .Select(x => (Guid?)x.CustomerSessionId)
                .FirstOrDefaultAsync();
        }

        public async Task<Guid?> GetOrderItemSessionIdAsync(
            Guid restaurantId,
            Guid orderItemId)
        {
            return await _context.OrderItems
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == orderItemId)
                .Select(x => (Guid?)x.Order.CustomerSessionId)
                .FirstOrDefaultAsync();
        }
    }
}