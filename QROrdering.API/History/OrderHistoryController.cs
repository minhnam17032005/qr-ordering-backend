using Microsoft.AspNetCore.Mvc;
using QROrdering.API.Extensions;
using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Common.Responses;
using QROrdering.Application.History.OrderHistories.DTOs.Requests;
using QROrdering.Application.History.OrderHistories.DTOs.Responses;
using QROrdering.Application.History.OrderHistories.Interfaces;

namespace QROrdering.API.Controllers.History
{
    [ApiController]
    [Route("api/restaurants/{restaurantId:guid}/order-histories")]
    public class OrderHistoriesController : ControllerBase
    {
        private readonly IOrderHistoryService _orderHistoryService;

        public OrderHistoriesController(
            IOrderHistoryService orderHistoryService)
        {
            _orderHistoryService = orderHistoryService;
        }

        // ============================================================
        // GET ORDER HISTORIES
        // ============================================================

        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<OrderHistoryListResponse>>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<PagedResponse<OrderHistoryListResponse>>>> GetOrderHistories(
            Guid restaurantId,
            [FromQuery] OrderHistoryPagedRequest request)
        {
            var response = await _orderHistoryService.GetOrderHistoriesAsync(
                restaurantId,
                request);

            return this.ApiOk(
                response,
                "Lấy danh sách lịch sử đơn hàng thành công.");
        }

        // ============================================================
        // GET ORDER HISTORY DETAIL
        // ============================================================

        [HttpGet("{orderId:guid}")]
        [ProducesResponseType(typeof(ApiResponse<OrderHistoryDetailResponse>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<OrderHistoryDetailResponse>>> GetOrderHistoryById(
            Guid restaurantId,
            Guid orderId)
        {
            var response = await _orderHistoryService.GetOrderHistoryByIdAsync(
                restaurantId,
                orderId);

            return this.ApiOk(
                response,
                "Lấy chi tiết lịch sử đơn hàng thành công.");
        }
    }
}