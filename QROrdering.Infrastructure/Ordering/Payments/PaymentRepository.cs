using Microsoft.EntityFrameworkCore;
using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Ordering.Payments.DTOs.Responses;
using QROrdering.Application.Ordering.Payments.Interfaces;
using QROrdering.Domain.Entities.Ordering;
using QROrdering.Domain.Enums;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.Ordering.Payments
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly QROrderingDbContext _context;

        public PaymentRepository(QROrderingDbContext context)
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
            PaymentStatus? status)
        {
            var query = _context.Payments
                .Where(x => x.RestaurantId == restaurantId);

            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

            return await query.CountAsync();
        }

        public async Task<List<PaymentListResponse>> GetPagedByRestaurantAsync(
            Guid restaurantId,
            PaymentStatus? status,
            PagedRequest request)
        {
            var query = _context.Payments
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

            var payments = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Skip((int)skip)
                .Take(request.PageSize)
                .Select(x => new
                {
                    x.Id,
                    x.CustomerSessionId,
                    TableNumber = x.CustomerSession.RestaurantTable.TableNumber,
                    x.PaymentMethod,
                    x.Status,
                    x.Amount,
                    x.CreatedAt,
                    x.PaidAt
                })
                .ToListAsync();

            return payments.Select(x => new PaymentListResponse
            {
                Id = x.Id,
                CustomerSessionId = x.CustomerSessionId,
                TableNumber = x.TableNumber,
                PaymentMethod = x.PaymentMethod.ToString(),
                Status = x.Status.ToString(),
                Amount = x.Amount,
                CreatedAt = x.CreatedAt,
                PaidAt = x.PaidAt
            }).ToList();
        }

        public async Task<PaymentResponse?> GetByIdInRestaurantAsync(
            Guid restaurantId,
            Guid paymentId)
        {
            var payment = await _context.Payments
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == paymentId)
                .Select(x => new
                {
                    x.Id,
                    x.RestaurantId,
                    x.CustomerSessionId,
                    TableNumber = x.CustomerSession.RestaurantTable.TableNumber,
                    x.PaymentMethod,
                    x.Status,
                    x.Amount,
                    x.TransactionCode,
                    x.PaidAt,
                    x.CreatedAt,
                    x.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (payment == null)
            {
                return null;
            }

            return new PaymentResponse
            {
                Id = payment.Id,
                RestaurantId = payment.RestaurantId,
                CustomerSessionId = payment.CustomerSessionId,
                TableNumber = payment.TableNumber,
                PaymentMethod = payment.PaymentMethod.ToString(),
                Status = payment.Status.ToString(),
                Amount = payment.Amount,
                TransactionCode = payment.TransactionCode,
                PaidAt = payment.PaidAt,
                CreatedAt = payment.CreatedAt,
                UpdatedAt = payment.UpdatedAt
            };
        }

        public async Task<Payment?> GetEntityByIdAsync(
            Guid restaurantId,
            Guid paymentId)
        {
            return await _context.Payments
                .FirstOrDefaultAsync(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == paymentId);
        }

        public async Task<Guid?> GetSessionIdByPaymentIdAsync(
            Guid restaurantId,
            Guid paymentId)
        {
            return await _context.Payments
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.Id == paymentId)
                .Select(x => (Guid?)x.CustomerSessionId)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> HasPendingBySessionAsync(
            Guid restaurantId,
            Guid customerSessionId)
        {
            return await _context.Payments
                .AnyAsync(x =>
                    x.RestaurantId == restaurantId &&
                    x.CustomerSessionId == customerSessionId &&
                    x.Status == PaymentStatus.Pending);
        }

        public async Task<decimal> CalculatePayableAmountAsync(
            Guid restaurantId,
            Guid customerSessionId)
        {
            return await _context.OrderItems
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.Order.CustomerSessionId == customerSessionId &&
                    x.Status != OrderItemStatus.Cancelled)
                .SumAsync(x =>
                    (decimal?)(x.Quantity * x.UnitPrice)) ?? 0m;
        }

        public Task AddAsync(Payment payment)
        {
            _context.Payments.Add(payment);
            return Task.CompletedTask;
        }

        public async Task FailPendingBySessionAsync(
            Guid restaurantId,
            Guid customerSessionId,
            DateTime now)
        {
            var payments = await _context.Payments
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.CustomerSessionId == customerSessionId &&
                    x.Status == PaymentStatus.Pending)
                .ToListAsync();

            foreach (var payment in payments)
            {
                payment.Status = PaymentStatus.Failed;
                payment.UpdatedAt = now;
            }
        }

        public async Task<bool> HasUncompletedOrdersBySessionAsync(
            Guid restaurantId,
            Guid customerSessionId)
        {
            return await _context.Orders
                .AsNoTracking()
                .AnyAsync(x =>
                    x.RestaurantId == restaurantId &&
                    x.CustomerSessionId == customerSessionId &&
                    (x.Status == OrderStatus.Pending ||
                     x.Status == OrderStatus.Preparing));
        }
    }
}