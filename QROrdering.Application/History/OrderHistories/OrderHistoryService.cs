using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Exceptions;
using QROrdering.Application.History.OrderHistories.DTOs.Requests;
using QROrdering.Application.History.OrderHistories.DTOs.Responses;
using QROrdering.Application.History.OrderHistories.Interfaces;

namespace QROrdering.Application.History.OrderHistories
{
    public class OrderHistoryService : IOrderHistoryService
    {
        private readonly IOrderHistoryRepository _orderHistoryRepository;

        public OrderHistoryService(
            IOrderHistoryRepository orderHistoryRepository)
        {
            _orderHistoryRepository = orderHistoryRepository;
        }

        // ============================================================
        // GET ORDER HISTORIES
        // ============================================================

        public async Task<PagedResponse<OrderHistoryListResponse>> GetOrderHistoriesAsync(
            Guid restaurantId,
            OrderHistoryPagedRequest request)
        {
            if (restaurantId == Guid.Empty)
            {
                throw new BadRequestException(
                    "RestaurantId không hợp lệ.");
            }

            if (request.FromDate.HasValue &&
                request.ToDate.HasValue &&
                request.FromDate.Value.Date > request.ToDate.Value.Date)
            {
                throw new BadRequestException(
                    "FromDate không được lớn hơn ToDate.");
            }

            var restaurantExists =
                await _orderHistoryRepository.RestaurantExistsAsync(restaurantId);

            if (!restaurantExists)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }

            var totalItems =
                await _orderHistoryRepository.CountByRestaurantAsync(
                    restaurantId,
                    request);

            var items =
                await _orderHistoryRepository.GetPagedByRestaurantAsync(
                    restaurantId,
                    request);

            var totalPages = (int)Math.Ceiling(
                totalItems / (double)request.PageSize);

            return new PagedResponse<OrderHistoryListResponse>
            {
                Items = items,
                Pagination = new PaginationMeta
                {
                    Page = request.Page,
                    PageSize = request.PageSize,
                    TotalItems = totalItems,
                    TotalPages = totalPages
                }
            };
        }

        // ============================================================
        // GET ORDER HISTORY DETAIL
        // ============================================================

        public async Task<OrderHistoryDetailResponse> GetOrderHistoryByIdAsync(
            Guid restaurantId,
            Guid orderId)
        {
            if (restaurantId == Guid.Empty || orderId == Guid.Empty)
            {
                throw new BadRequestException(
                    "RestaurantId hoặc OrderId không hợp lệ.");
            }

            var restaurantExists =
                await _orderHistoryRepository.RestaurantExistsAsync(restaurantId);

            if (!restaurantExists)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }

            var response =
                await _orderHistoryRepository.GetByOrderIdInRestaurantAsync(
                    restaurantId,
                    orderId);

            if (response == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy lịch sử đơn hàng.");
            }

            return response;
        }
    }
}