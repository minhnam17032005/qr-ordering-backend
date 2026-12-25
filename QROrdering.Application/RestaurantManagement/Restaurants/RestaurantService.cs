using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Exceptions;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Restaurants.Interfaces;

namespace QROrdering.Application.RestaurantManagement.Restaurants
{
    public class RestaurantService : IRestaurantService
    {
        private readonly IRestaurantRepository _restaurantRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public RestaurantService(
            IRestaurantRepository restaurantRepository,
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser)
        {
            _restaurantRepository = restaurantRepository;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        // NOTE:
        // - Kiểm tra IsActiveMemberAsync: xác nhận người gửi là thành viên đang hoạt động của nhà hàng.
        // - Kiểm tra IsActiveAdminAsync: xác nhận người gửi có quyền Admin.
        // - Các thao tác cập nhật thông tin nhà hàng và phân công/xóa Notification Manager
        //   chỉ cho phép Admin thực hiện.

        // ============================================================
        // VALIDATE ACTIVE RESTAURANT MEMBER
        // ============================================================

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
        // GET RESTAURANT
        // ============================================================

        public async Task<RestaurantResponse> GetByIdAsync(
            Guid restaurantId)
        {
            var restaurant = await _restaurantRepository
                .GetByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException("Không tìm thấy nhà hàng.");
            }

            await EnsureActiveMemberAsync(restaurantId);

            return restaurant;
        }

        // ============================================================
        // UPDATE RESTAURANT
        // ============================================================

        public async Task<RestaurantResponse> UpdateAsync(
            Guid restaurantId,
            UpdateRestaurantRequest request)
        {
            if (request is null)
            {
                throw new BadRequestException(
                    "Dữ liệu cập nhật không được để trống.");
            }

            var restaurant = await _restaurantRepository
                .GetEntityByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException("Không tìm thấy nhà hàng.");
            }

            await EnsureActiveMemberAsync(restaurantId);

            restaurant.Name = request.Name.Trim();
            restaurant.Address = request.Address.Trim();
            restaurant.PhoneNumber = request.PhoneNumber.Trim();
            restaurant.Email = request.Email.Trim();

            restaurant.Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();

            restaurant.LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl)
                ? null
                : request.LogoUrl.Trim();

            await _unitOfWork.SaveChangesAsync();

            return await GetByIdAsync(restaurantId);
        }

        // ============================================================
        // GET NOTIFICATION MANAGER CANDIDATES
        // ============================================================

        public async Task<List<NotificationManagerCandidateResponse>>
            GetNotificationManagerCandidatesAsync(Guid restaurantId)
        {
            var restaurantExists = await _restaurantRepository
                .GetByIdAsync(restaurantId);

            if (restaurantExists == null)
            {
                throw new NotFoundException("Không tìm thấy nhà hàng.");
            }

            await EnsureActiveMemberAsync(restaurantId);

            return await _restaurantRepository
                .GetNotificationManagerCandidatesAsync(restaurantId);
        }

        // ============================================================
        // ASSIGN NOTIFICATION MANAGER
        // ============================================================

        public async Task<RestaurantResponse> AssignNotificationManagerAsync(
            Guid restaurantId,
            AssignNotificationManagerRequest request)
        {
            if (request is null)
            {
                throw new BadRequestException(
                    "Dữ liệu phân công không được để trống.");
            }

            var restaurant = await _restaurantRepository
                .GetEntityByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException("Không tìm thấy nhà hàng.");
            }

            await EnsureActiveMemberAsync(restaurantId);

            if (request.UserId == Guid.Empty)
            {
                throw new BadRequestException("UserId không hợp lệ.");
            }

            var isEligible = await _restaurantRepository
                .IsEligibleNotificationManagerAsync(
                    restaurantId,
                    request.UserId);

            if (!isEligible)
            {
                throw new BadRequestException(
                    "Người được chọn không phải thành viên đang hoạt động của nhà hàng.");
            }

            restaurant.NotificationManagerUserId = request.UserId;

            await _unitOfWork.SaveChangesAsync();

            return await GetByIdAsync(restaurantId);
        }

        // ============================================================
        // REMOVE NOTIFICATION MANAGER
        // ============================================================

        public async Task<RestaurantResponse> RemoveNotificationManagerAsync(
            Guid restaurantId)
        {
            var restaurant = await _restaurantRepository
                .GetEntityByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException("Không tìm thấy nhà hàng.");
            }

            await EnsureActiveMemberAsync(restaurantId);

            if (!restaurant.NotificationManagerUserId.HasValue)
            {
                throw new BadRequestException(
                    "Nhà hàng chưa phân công người phụ trách nhận thông báo.");
            }

            restaurant.NotificationManagerUserId = null;

            await _unitOfWork.SaveChangesAsync();

            return await GetByIdAsync(restaurantId);
        }
    }
}