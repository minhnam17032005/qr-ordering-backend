
using QROrdering.Application.Authentication.Interfaces;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Exceptions;
using QROrdering.Application.Platform.Registrations.Interfaces;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Restaurants.Interfaces;
using QROrdering.Domain.Entities.Platform;
using QROrdering.Domain.Enums;

namespace QROrdering.Application.RestaurantManagement.Restaurants
{
    public class RestaurantRegistrationService
        : IRestaurantRegistrationService
    {
        private readonly IPlatformServiceRegistrationRepository
            _registrationRepository;

        private readonly ICurrentUserService _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public RestaurantRegistrationService(
            IPlatformServiceRegistrationRepository registrationRepository,
            ICurrentUserService currentUser,
            IUnitOfWork unitOfWork)
        {
            _registrationRepository = registrationRepository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<CreateRestaurantRegistrationResponse> CreateAsync(
            CreateRestaurantRegistrationRequest request)
        {
            var userId = _currentUser.UserId;

            if (userId == Guid.Empty)
            {
                throw new UnauthorizedException(
                    "Không xác định được tài khoản đăng nhập.");
            }

            // Validate phone number
            if (string.IsNullOrWhiteSpace(request.PhoneNumber) &&
                string.IsNullOrWhiteSpace(request.RestaurantPhoneNumber))
            {
                throw new BadRequestException(
                    "Vui lòng cung cấp số điện thoại người đăng ký hoặc số điện thoại nhà hàng.");
            }

            // Check pending registration
            var hasPendingRegistration =
                await _registrationRepository
                    .HasPendingRegistrationAsync(userId);

            if (hasPendingRegistration)
            {
                throw new BadRequestException(
                    "Bạn đã có đơn đăng ký đang chờ xét duyệt.");
            }

            var registration = new ServiceRegistration
            {
                Id = Guid.NewGuid(),

                // Người đăng ký
                UserId = userId,
                ContactName = request.ContactName.Trim(),
                Email = request.Email.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                    ? null
                    : request.PhoneNumber.Trim(),

                // Nhà hàng
                RestaurantName = request.RestaurantName.Trim(),
                RestaurantAddress = request.RestaurantAddress.Trim(),
                RestaurantPhoneNumber =
                    string.IsNullOrWhiteSpace(request.RestaurantPhoneNumber)
                        ? null
                        : request.RestaurantPhoneNumber.Trim(),

                RestaurantEmail =
                    string.IsNullOrWhiteSpace(request.RestaurantEmail)
                        ? null
                        : request.RestaurantEmail.Trim(),

                RestaurantDescription =
                    string.IsNullOrWhiteSpace(request.RestaurantDescription)
                        ? null
                        : request.RestaurantDescription.Trim(),

                RestaurantLogoUrl =
                    string.IsNullOrWhiteSpace(request.RestaurantLogoUrl)
                        ? null
                        : request.RestaurantLogoUrl.Trim(),

                // Trạng thái
                Status = ServiceRegistrationStatus.Pending,
                Note = null,

                // Platform xử lý
                ProcessedByPlatformAdminId = null,
                ProcessedAt = null,

                // Chưa tạo Restaurant
                RestaurantId = null
            };

            await _registrationRepository.AddAsync(registration);

            await _unitOfWork.SaveChangesAsync();

            return new CreateRestaurantRegistrationResponse
            {
                Id = registration.Id,
                RestaurantName = registration.RestaurantName,
                Status = registration.Status.ToString(),
                CreatedAt = registration.CreatedAt
            };
        }
    }
}
