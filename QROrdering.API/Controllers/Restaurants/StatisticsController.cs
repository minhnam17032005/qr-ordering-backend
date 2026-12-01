using Microsoft.AspNetCore.Mvc;
using QROrdering.API.Extensions;
using QROrdering.Application.Common.Responses;
using QROrdering.Application.RestaurantManagement.Statistics.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Statistics.Interfaces;

namespace QROrdering.API.Controllers.Restaurants
{
    [ApiController]
    [Route("api/restaurants/{restaurantId:guid}/statistics")]
    public class StatisticsController : ControllerBase
    {
        private readonly IStatisticsService _statisticsService;

        public StatisticsController(
            IStatisticsService statisticsService)
        {
            _statisticsService = statisticsService;
        }

        // ============================================================
        // GET OVERVIEW
        // ============================================================

        [HttpGet("overview")]
        [ProducesResponseType(
            typeof(ApiResponse<StatisticsOverviewResponse>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ErrorResponse),
            StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
            typeof(ErrorResponse),
            StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<StatisticsOverviewResponse>>>
            GetOverview(
                Guid restaurantId,
                [FromQuery] DateTime? fromDate,
                [FromQuery] DateTime? toDate)
        {
            var response = await _statisticsService.GetOverviewAsync(
                restaurantId,
                fromDate,
                toDate);

            return this.ApiOk(
                response,
                "Lấy thống kê tổng quan thành công.");
        }

        // ============================================================
        // GET DAILY STATISTICS
        // ============================================================

        [HttpGet("daily")]
        [ProducesResponseType(
            typeof(ApiResponse<List<DailyStatisticsResponse>>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ErrorResponse),
            StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
            typeof(ErrorResponse),
            StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<List<DailyStatisticsResponse>>>>
            GetDaily(
                Guid restaurantId,
                [FromQuery] DateTime? fromDate,
                [FromQuery] DateTime? toDate)
        {
            var response = await _statisticsService.GetDailyAsync(
                restaurantId,
                fromDate,
                toDate);

            return this.ApiOk(
                response,
                "Lấy thống kê theo ngày thành công.");
        }
    }
}