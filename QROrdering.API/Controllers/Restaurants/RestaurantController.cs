using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QROrdering.API.Extensions;
using QROrdering.Application.Common.Responses;
using QROrdering.Application.RestaurantManagement.Restaurants;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Restaurants.Interfaces;

namespace QROrdering.API.Controllers.Restaurants
{
    [ApiController]
    [Route("api/restaurants/{restaurantId:guid}")]
    public class RestaurantController : ControllerBase
    {
        private readonly IRestaurantService _restaurantService;
        private readonly IRestaurantRegistrationService _restaurantRegistrationService;

        public RestaurantController(
        IRestaurantService restaurantService,
        IRestaurantRegistrationService restaurantRegistrationService)
        {
            _restaurantService = restaurantService;
            _restaurantRegistrationService = restaurantRegistrationService;
        }

        // ============================================================
        // GET RESTAURANT
        // ============================================================

        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<RestaurantResponse>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>>
            GetById(Guid restaurantId)
        {
            var response = await _restaurantService.GetByIdAsync(
                restaurantId);

            return this.ApiOk(
                response,
                "Lấy thông tin nhà hàng thành công.");
        }

        // ============================================================
        // UPDATE RESTAURANT
        // ============================================================

        [HttpPut]
        [ProducesResponseType(typeof(ApiResponse<RestaurantResponse>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>>
            Update(
                Guid restaurantId,
                [FromBody] UpdateRestaurantRequest request)
        {
            var response = await _restaurantService.UpdateAsync(
                restaurantId,
                request);

            return this.ApiOk(
                response,
                "Cập nhật thông tin nhà hàng thành công.");
        }

        // ============================================================
        // GET NOTIFICATION MANAGER CANDIDATES
        // ============================================================

        [HttpGet("notification-manager/candidates")]
        [ProducesResponseType(typeof(ApiResponse<List<NotificationManagerCandidateResponse>>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<
            ActionResult<ApiResponse<List<NotificationManagerCandidateResponse>>>>
            GetNotificationManagerCandidates(Guid restaurantId)
        {
            var response = await _restaurantService
                .GetNotificationManagerCandidatesAsync(restaurantId);

            return this.ApiOk(
                response,
                "Lấy danh sách người đủ điều kiện nhận thông báo thành công.");
        }

        // ============================================================
        // ASSIGN NOTIFICATION MANAGER
        // ============================================================

        [HttpPut("notification-manager")]
        [ProducesResponseType(typeof(ApiResponse<RestaurantResponse>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>>
            AssignNotificationManager(
                Guid restaurantId,
                [FromBody] AssignNotificationManagerRequest request)
        {
            var response = await _restaurantService
                .AssignNotificationManagerAsync(restaurantId, request);

            return this.ApiOk(
                response,
                "Phân công người phụ trách nhận thông báo thành công.");
        }

        // ============================================================
        // REMOVE NOTIFICATION MANAGER
        // ============================================================

        [HttpDelete("notification-manager")]
        [ProducesResponseType(typeof(ApiResponse<RestaurantResponse>),StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiResponse<RestaurantResponse>>>
            RemoveNotificationManager(Guid restaurantId)
        {
            var response = await _restaurantService
                .RemoveNotificationManagerAsync(restaurantId);

            return this.ApiOk(
                response,
                "Hủy phân công người phụ trách nhận thông báo thành công.");
        }


        // ============================================================
        // CREATE RESTAURANT REGISTRATION
        // ============================================================

        [Authorize]
        [HttpPost("~/api/restaurants/registrations")]
        [ProducesResponseType(typeof(ApiResponse<CreateRestaurantRegistrationResponse>),StatusCodes.Status200OK)]
        [ProducesResponseType( typeof(ErrorResponse),StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status401Unauthorized)]
        public async Task<
            ActionResult<ApiResponse<CreateRestaurantRegistrationResponse>>>
            CreateRegistration(
                [FromBody] CreateRestaurantRegistrationRequest request)
        {
            var response = await _restaurantRegistrationService
                .CreateAsync(request);

            return this.ApiOk(
                response,
                "Gửi đơn đăng ký nhà hàng thành công.");
        }

    }
}