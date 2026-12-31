using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Common.Notifications;
using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Exceptions;
using QROrdering.Application.Ordering.CustomerSessions.DTOs.Responses;
using QROrdering.Application.Ordering.CustomerSessions.Interfaces;
using QROrdering.Application.Ordering.Orders.DTOs.Requests;
using QROrdering.Application.Ordering.Orders.DTOs.Responses;
using QROrdering.Application.Ordering.Orders.Interfaces;
using QROrdering.Application.Ordering.Payments.Interfaces;
using QROrdering.Application.RestaurantManagement.Restaurants.Interfaces;
using QROrdering.Domain.Entities.Ordering;
using QROrdering.Domain.Enums;

namespace QROrdering.Application.Ordering.Orders
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ICustomerSessionRepository _sessionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHashService _hashService;
        private readonly IPaymentRepository _paymentRepository;
        private readonly INotificationService _notificationService;
        private readonly IRestaurantRepository _restaurantRepository;
        private readonly ICurrentUserService _currentUser;

        public OrderService(
            IOrderRepository orderRepository,
            ICustomerSessionRepository sessionRepository,
            IUnitOfWork unitOfWork,
            IHashService hashService,
            IPaymentRepository paymentRepository,
            INotificationService notificationService,
            IRestaurantRepository restaurantRepository,
            ICurrentUserService currentUser)
        {
            _orderRepository = orderRepository;
            _sessionRepository = sessionRepository;
            _paymentRepository = paymentRepository;
            _unitOfWork = unitOfWork;
            _hashService = hashService;
            _notificationService = notificationService;
            _restaurantRepository = restaurantRepository;
            _currentUser = currentUser;
        }
        private async Task EnsureActiveMemberAsync(Guid restaurantId)
        {
            var isMember = await _restaurantRepository
                .IsActiveMemberAsync(
                    _currentUser.UserId,
                    restaurantId);

            if (!isMember)
            {
                throw new ForbiddenException(
                    "Bạn không phải thành viên đang hoạt động của nhà hàng này.");
            }
        }

        // ============================================================
        // CUSTOMER APIs
        // ============================================================


        public async Task<OrderDetailResponse> CreateOrderAsync(
            OrderCreateRequest request,
            string sessionToken)
        {
            // Lấy thông tin session từ token.
            // Trạng thái Active sẽ được kiểm tra lại sau khi khóa session.
            var sessionInfo = await GetActiveSessionAsync(sessionToken);

            Guid orderId;
            string orderCode;

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                // Khóa CustomerSession trước mọi thao tác nghiệp vụ.
                var session = await _sessionRepository.GetByIdForUpdateAsync(
                    sessionInfo.RestaurantId,
                    sessionInfo.Id);

                if (session == null ||
                    session.Status != CustomerSessionStatus.Active)
                {
                    throw new BadRequestException(
                        "Phiên khách hàng không còn hoạt động.");
                }

                if (request.Items == null || request.Items.Count == 0)
                {
                    throw new BadRequestException(
                        "Đơn hàng phải có ít nhất một sản phẩm.");
                }

                if (request.Items.Any(x =>
                    x.ProductId == Guid.Empty || x.Quantity <= 0))
                {
                    throw new BadRequestException(
                        "Thông tin sản phẩm hoặc số lượng không hợp lệ.");
                }

                var duplicateProduct = request.Items
                    .GroupBy(x => x.ProductId)
                    .Any(x => x.Count() > 1);

                if (duplicateProduct)
                {
                    throw new BadRequestException(
                        "Sản phẩm bị trùng trong danh sách đặt hàng.");
                }

                var productIds = request.Items
                    .Select(x => x.ProductId)
                    .ToList();

                var products = await _orderRepository
                    .GetActiveProductsForOrderAsync(
                        session.RestaurantId,
                        productIds);

                if (products.Count != productIds.Count)
                {
                    throw new BadRequestException(
                        "Một hoặc nhiều sản phẩm không tồn tại, không thuộc nhà hàng hoặc đã ngừng kinh doanh.");
                }

                var productDictionary = products.ToDictionary(x => x.Id);
                var now = DateTime.UtcNow;

                var order = new Order
                {
                    RestaurantId = session.RestaurantId,
                    CustomerSessionId = session.Id,
                    OrderCode = GenerateOrderCode(),
                    Status = OrderStatus.Pending,
                    Note = NormalizeOptionalString(request.Note),
                    TotalAmount = 0,
                    CreatedAt = now
                };

                foreach (var itemRequest in request.Items)
                {
                    var product = productDictionary[itemRequest.ProductId];

                    var orderItem = new OrderItem
                    {
                        RestaurantId = session.RestaurantId,
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = itemRequest.Quantity,
                        UnitPrice = product.Price,
                        Note = NormalizeOptionalString(itemRequest.Note),
                        Status = OrderItemStatus.Pending,
                        CreatedAt = now
                    };

                    order.OrderItems.Add(orderItem);

                    order.TotalAmount += product.Price * itemRequest.Quantity;
                }

                await _orderRepository.AddAsync(order);

                // Đơn hàng mới làm thay đổi số tiền phải thanh toán.
                // Payment Pending cũ phải chuyển thành Failed.
                await _paymentRepository.FailPendingBySessionAsync(
                    session.RestaurantId,
                    session.Id,
                    now);

                await _unitOfWork.SaveChangesAsync();

                // Lấy ID sau khi SaveChanges để bảo đảm entity đã có ID được lưu.
                orderId = order.Id;
                orderCode = order.OrderCode;

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            // Truy vấn lại đơn hàng theo CustomerSession sau khi transaction commit.
            var response = await _orderRepository.GetCustomerOrderByIdAsync(
                sessionInfo.Id,
                orderId);

            if (response == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy đơn hàng sau khi tạo.");
            }

            // Gửi thông báo sau khi đã lưu và lấy được dữ liệu đơn hàng.
            await _notificationService.NotifyRestaurantManagerAsync(
                new NotificationMessage
                {
                    Type = "NewOrder",
                    Title = "Có đơn hàng mới",
                    Content = $"Đơn hàng {orderCode} vừa được tạo.",
                    RestaurantId = sessionInfo.RestaurantId,
                    ReferenceId = orderId
                });

            return response;
        }

        public async Task<PagedResponse<OrderListResponse>>
            GetCustomerOrdersAsync(
                string sessionToken,
                PagedRequest request)
        {
            var session = await GetActiveSessionAsync(sessionToken);

            var totalItems = await _orderRepository.CountCustomerOrdersAsync(
                session.Id);

            var items = await _orderRepository.GetCustomerOrdersPagedAsync(
                session.Id,
                request);

            return CreatePagedResponse(items, request, totalItems);
        }

        public async Task<OrderDetailResponse> GetCustomerOrderByIdAsync(
            string sessionToken,
            Guid orderId)
        {
            if (orderId == Guid.Empty)
            {
                throw new BadRequestException("OrderId không hợp lệ.");
            }

            var session = await GetActiveSessionAsync(sessionToken);

            var order = await _orderRepository.GetCustomerOrderByIdAsync(
                session.Id,
                orderId);

            if (order == null)
            {
                throw new NotFoundException("Không tìm thấy đơn hàng.");
            }

            return order;
        }

        // ============================================================
        // RESTAURANT APIs
        // ============================================================

        public async Task<PagedResponse<OrderListResponse>>GetRestaurantOrdersAsync(
                Guid restaurantId,
                OrderStatus? status,
                PagedRequest request)
        {
            await ValidateRestaurantAsync(restaurantId);
            await EnsureActiveMemberAsync(restaurantId);

            var totalItems = await _orderRepository
                .CountRestaurantOrdersAsync(restaurantId, status);

            var items = await _orderRepository
                .GetRestaurantOrdersPagedAsync(
                    restaurantId,
                    status,
                    request);

            return CreatePagedResponse(items, request, totalItems);
        }

        public async Task<OrderDetailResponse> GetRestaurantOrderByIdAsync(
            Guid restaurantId,
            Guid orderId)
        {
            await ValidateRestaurantAsync(restaurantId);
            await EnsureActiveMemberAsync(restaurantId);

            if (orderId == Guid.Empty)
            {
                throw new BadRequestException("OrderId không hợp lệ.");
            }

            var order = await _orderRepository.GetRestaurantOrderByIdAsync(
                restaurantId,
                orderId);

            if (order == null)
            {
                throw new NotFoundException("Không tìm thấy đơn hàng.");
            }

            return order;
        }

        public async Task<OrderItemStatusResponse> UpdateOrderItemStatusAsync(
            Guid restaurantId,
            Guid orderItemId,
            OrderItemStatusUpdateRequest request)
        {
            await ValidateRestaurantAsync(restaurantId);
            await EnsureActiveMemberAsync(restaurantId);

            if (orderItemId == Guid.Empty)
            {
                throw new BadRequestException(
                    "OrderItemId không hợp lệ.");
            }

            // Lấy SessionId trước transaction.
            var sessionId = await _orderRepository.GetOrderItemSessionIdAsync(
                restaurantId,
                orderItemId);

            if (!sessionId.HasValue)
            {
                throw new NotFoundException(
                    "Không tìm thấy sản phẩm trong đơn hàng.");
            }

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                // Khóa CustomerSession trước khi cập nhật OrderItem.
                var session = await _sessionRepository.GetByIdForUpdateAsync(
                    restaurantId,
                    sessionId.Value);

                if (session == null ||
                    session.Status != CustomerSessionStatus.Active)
                {
                    throw new BadRequestException(
                        "Phiên khách hàng không còn hoạt động.");
                }

                // Chỉ truy vấn entity sau khi đã khóa session.
                var orderItem = await _orderRepository
                    .GetOrderItemWithOrderAsync(
                        restaurantId,
                        orderItemId);

                if (orderItem == null)
                {
                    throw new NotFoundException(
                        "Không tìm thấy sản phẩm trong đơn hàng.");
                }

                if (orderItem.Order.CustomerSessionId != session.Id)
                {
                    throw new BadRequestException(
                        "Sản phẩm không thuộc phiên khách hàng hợp lệ.");
                }

                if (!IsValidItemStatusTransition(
                    orderItem.Status,
                    request.Status))
                {
                    throw new BadRequestException(
                        "Không thể chuyển trạng thái món ăn theo yêu cầu.");
                }

                var now = DateTime.UtcNow;

                orderItem.Status = request.Status;
                orderItem.UpdatedAt = now;

                orderItem.Order.Status = CalculateOrderStatus(
                    orderItem.Order.OrderItems);

                orderItem.Order.UpdatedAt = now;

                // Chỉ khi hủy món mới làm thay đổi số tiền phải thanh toán.
                if (request.Status == OrderItemStatus.Cancelled)
                {
                    orderItem.Order.TotalAmount = CalculateOrderTotalAmount(
                        orderItem.Order.OrderItems);

                    await _paymentRepository.FailPendingBySessionAsync(
                        restaurantId,
                        session.Id,
                        now);
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();

                return new OrderItemStatusResponse
                {
                    Id = orderItem.Id,
                    OrderId = orderItem.OrderId,
                    Status = orderItem.Status.ToString(),
                    OrderStatus = orderItem.Order.Status.ToString()
                };
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<OrderStatusResponse> CancelUncompletedItemsAsync(
            Guid restaurantId,
            Guid orderId)
        {
            await ValidateRestaurantAsync(restaurantId);
            await EnsureActiveMemberAsync(restaurantId);

            if (orderId == Guid.Empty)
            {
                throw new BadRequestException("OrderId không hợp lệ.");
            }

            // Xác định session cần khóa.
            var sessionId = await _orderRepository.GetOrderSessionIdAsync(
                restaurantId,
                orderId);

            if (!sessionId.HasValue)
            {
                throw new NotFoundException("Không tìm thấy đơn hàng.");
            }

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var session = await _sessionRepository.GetByIdForUpdateAsync(
                    restaurantId,
                    sessionId.Value);

                if (session == null ||
                    session.Status != CustomerSessionStatus.Active)
                {
                    throw new BadRequestException(
                        "Phiên khách hàng không còn hoạt động.");
                }

                var order = await _orderRepository.GetOrderEntityByIdAsync(
                    restaurantId,
                    orderId);

                if (order == null)
                {
                    throw new NotFoundException("Không tìm thấy đơn hàng.");
                }

                if (order.CustomerSessionId != session.Id)
                {
                    throw new BadRequestException(
                        "Đơn hàng không thuộc phiên khách hàng hợp lệ.");
                }

                var itemsToCancel = order.OrderItems
                    .Where(item =>
                        item.Status == OrderItemStatus.Pending ||
                        item.Status == OrderItemStatus.Preparing)
                    .ToList();

                if (itemsToCancel.Count == 0)
                {
                    throw new BadRequestException(
                        "Không có món nào chưa hoàn thành để hủy.");
                }

                var now = DateTime.UtcNow;

                foreach (var item in itemsToCancel)
                {
                    item.Status = OrderItemStatus.Cancelled;
                    item.UpdatedAt = now;
                }

                // Tự động xác định trạng thái Order từ toàn bộ OrderItem.
                order.Status = CalculateOrderStatus(order.OrderItems);

                // Tính lại tổng tiền, loại trừ các món đã hủy.
                order.TotalAmount = CalculateOrderTotalAmount(order.OrderItems);

                order.UpdatedAt = now;

                // Hủy Payment Pending vì số tiền phải thanh toán của Session đã thay đổi.
                await _paymentRepository.FailPendingBySessionAsync(
                    restaurantId,
                    session.Id,
                    now);

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();

                return new OrderStatusResponse
                {
                    Id = order.Id,
                    Status = order.Status.ToString()
                };
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        // ============================================================
        // PRIVATE METHODS
        // ============================================================

        private async Task<CustomerSessionDetailResponse> GetActiveSessionAsync(string sessionToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new BadRequestException(
                    "SessionToken không hợp lệ.");
            }

            var tokenHash = _hashService.Hash(sessionToken);

            var session = await _sessionRepository.GetByTokenHashAsync(
                tokenHash);

            if (session == null)
            {
                throw new NotFoundException(
                    "Phiên khách hàng không tồn tại hoặc đã kết thúc.");
            }

            return session;
        }

        private async Task ValidateRestaurantAsync(Guid restaurantId)
        {
            if (restaurantId == Guid.Empty)
            {
                throw new BadRequestException(
                    "RestaurantId không hợp lệ.");
            }

            var exists = await _orderRepository.RestaurantExistsAsync(
                restaurantId);

            if (!exists)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }
        }

        private static bool IsValidItemStatusTransition(
            OrderItemStatus currentStatus,
            OrderItemStatus newStatus)
        {
            return (currentStatus, newStatus) switch
            {
                (OrderItemStatus.Pending,
                    OrderItemStatus.Preparing) => true,

                (OrderItemStatus.Pending,
                    OrderItemStatus.Cancelled) => true,

                (OrderItemStatus.Preparing,
                    OrderItemStatus.Completed) => true,

                (OrderItemStatus.Preparing,
                    OrderItemStatus.Cancelled) => true,

                _ => false
            };
        }

        private static OrderStatus CalculateOrderStatus(IEnumerable<OrderItem> items)
        {
            var itemList = items.ToList();

            if (itemList.Count == 0)
            {
                throw new InvalidOperationException(
                    "Order không có OrderItem.");
            }

            if (itemList.All(x =>
                x.Status == OrderItemStatus.Cancelled))
            {
                return OrderStatus.Cancelled;
            }

            if (itemList.All(x =>
                x.Status == OrderItemStatus.Completed ||
                x.Status == OrderItemStatus.Cancelled))
            {
                return OrderStatus.Completed;
            }

            if (itemList.Any(x =>
                x.Status == OrderItemStatus.Preparing ||
                x.Status == OrderItemStatus.Completed))
            {
                return OrderStatus.Preparing;
            }

            return OrderStatus.Pending;
        }

        private static decimal CalculateOrderTotalAmount(IEnumerable<OrderItem> items)
        {
            return items
                .Where(x => x.Status != OrderItemStatus.Cancelled)
                .Sum(x => x.UnitPrice * x.Quantity);
        }

        private static string GenerateOrderCode()
        {
            return $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"
                .Substring(0, 21)
                .ToUpperInvariant();
        }

        private static string? NormalizeOptionalString(string? value)
        {
            var normalized = value?.Trim();

            return string.IsNullOrWhiteSpace(normalized)
                ? null
                : normalized;
        }

        private static PagedResponse<T> CreatePagedResponse<T>(
            List<T> items,
            PagedRequest request,
            int totalItems)
        {
            return new PagedResponse<T>
            {
                Items = items,
                Pagination = new PaginationMeta
                {
                    Page = request.Page,
                    PageSize = request.PageSize,
                    TotalItems = totalItems,
                    TotalPages = (int)Math.Ceiling(
                        (double)totalItems / request.PageSize)
                }
            };
        }
    }
}