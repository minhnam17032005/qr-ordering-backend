using System.Data;
using QROrdering.Application.Authentication.Interfaces;
using QROrdering.Application.Authorization.Interfaces;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Exceptions;
using QROrdering.Application.Membership.Interfaces;
using QROrdering.Application.Platform.Registrations.DTOs.Responses;
using QROrdering.Application.Platform.Registrations.Interfaces;
using QROrdering.Application.Platform.Restaurants.Interfaces;
using QROrdering.Domain.Entities.Authorization;
using QROrdering.Domain.Entities.Membership;
using QROrdering.Domain.Entities.Platform;
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Domain.Enums;

namespace QROrdering.Application.Platform.Registrations
{
    public class PlatformServiceRegistrationService
        : IPlatformServiceRegistrationService
    {
        private readonly IPlatformServiceRegistrationRepository _registrationRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPlatformRestaurantRepository _restaurantRepository;
        private readonly IRestaurantMemberRepository _restaurantMemberRepository;
        private readonly IMemberRoleRepository _memberRoleRepository;
        private readonly IRestaurantRoleProvisioningService _roleProvisioningService;

        public PlatformServiceRegistrationService(
            IPlatformServiceRegistrationRepository registrationRepository,
            IUnitOfWork unitOfWork,
 
            ICurrentUserService currentUser,
            IPlatformRestaurantRepository restaurantRepository,
            IRestaurantMemberRepository restaurantMemberRepository,
            IMemberRoleRepository memberRoleRepository,
            IRestaurantRoleProvisioningService roleProvisioningService
            )
        {
            _registrationRepository = registrationRepository;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _restaurantMemberRepository = restaurantMemberRepository;
            _memberRoleRepository = memberRoleRepository;
            _restaurantRepository = restaurantRepository;
            _roleProvisioningService = roleProvisioningService;
        }

        public async Task<PagedResponse<PlatformServiceRegistrationListResponse>> GetRegistrationsAsync(
                PagedRequest request)
        {
            var totalItems =
                await _registrationRepository.CountAsync();

            var registrations =
                await _registrationRepository.GetPagedAsync(
                    request.Page,
                    request.PageSize);

            var items = registrations
                .Select(x =>
                    new PlatformServiceRegistrationListResponse
                    {
                        Id = x.Id,
                        ContactName = x.ContactName,
                        RestaurantName = x.RestaurantName,
                        Email = x.Email,
                        PhoneNumber = x.PhoneNumber,
                        Status = x.Status.ToString(),
                        CreatedAt = x.CreatedAt
                    })
                .ToList();

            var totalPages =
                (int)Math.Ceiling(
                    (double)totalItems /
                    request.PageSize);

            return new PagedResponse<
                PlatformServiceRegistrationListResponse>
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

        public async Task<PlatformServiceRegistrationDetailResponse> GetRegistrationByIdAsync(Guid registrationId)
        {
            var registration =
                await _registrationRepository
                    .GetByIdWithDetailsAsync(
                        registrationId);

            if (registration == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy đơn đăng ký.");
            }

            return new PlatformServiceRegistrationDetailResponse
            {
                Id = registration.Id,

                // Người đăng ký

                UserId = registration.UserId,
                ContactName = registration.ContactName,
                Email = registration.Email,
                PhoneNumber = registration.PhoneNumber,


                // Thông tin nhà hàng

                RestaurantName = registration.RestaurantName,
                RestaurantAddress = registration.RestaurantAddress,
                RestaurantPhoneNumber = registration.RestaurantPhoneNumber,
                RestaurantEmail = registration.RestaurantEmail,
                RestaurantDescription = registration.RestaurantDescription,
                RestaurantLogoUrl = registration.RestaurantLogoUrl,


                // Trạng thái

                Status = registration.Status.ToString(),
                Note = registration.Note,


                // Platform xử lý

                ProcessedByPlatformAdminId =
                    registration.ProcessedByPlatformAdminId,
                ProcessedAt =
                    registration.ProcessedAt,


                // Restaurant

                RestaurantId = registration.RestaurantId,

                CreatedAt = registration.CreatedAt,
                UpdatedAt = registration.UpdatedAt
            };
        }


        public async Task ApproveRegistrationAsync(Guid registrationId)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var registration =
                    await _registrationRepository.GetByIdForUpdateAsync(
                        registrationId);

                if (registration == null)
                {
                    throw new NotFoundException(
                        "Không tìm thấy đơn đăng ký.");
                }

                if (registration.Status != ServiceRegistrationStatus.Pending)
                {
                    throw new BadRequestException(
                        "Đơn đăng ký không ở trạng thái Pending.");
                }

                var platformAdminId = _currentUser.UserId;
                var now = DateTime.UtcNow;

                // 1. Create Restaurant
                var restaurant = new Restaurant
                {
                    Id = Guid.NewGuid(),
                    Name = registration.RestaurantName,
                    Address = registration.RestaurantAddress,
                    PhoneNumber =
                        registration.RestaurantPhoneNumber
                        ?? registration.PhoneNumber
                        ?? string.Empty,
                    Email =
                        registration.RestaurantEmail
                        ?? registration.Email,
                    Description = registration.RestaurantDescription,
                    LogoUrl = registration.RestaurantLogoUrl,
                    IsActive = true
                };

                await _restaurantRepository.AddAsync(restaurant);

                // 2. Create Default Roles + Permissions
                var adminRoleId =
                    await _roleProvisioningService.CreateDefaultRolesAsync(
                        restaurant.Id);

                // 3. Create RestaurantMember
                var restaurantMember = new RestaurantMember
                {
                    Id = Guid.NewGuid(),
                    UserId = registration.UserId,
                    RestaurantId = restaurant.Id,
                    IsActive = true
                };

                await _restaurantMemberRepository.AddAsync(restaurantMember);

                // 4. Assign Admin Role
                var memberRole = new MemberRole
                {
                    Id = Guid.NewGuid(),
                    RestaurantId = restaurant.Id,
                    RestaurantMemberId = restaurantMember.Id,
                    RoleId = adminRoleId
                };

                await _memberRoleRepository.AddAsync(memberRole);

                // 5. Update Registration
                registration.Status = ServiceRegistrationStatus.Approved;
                registration.RestaurantId = restaurant.Id;
                registration.ProcessedByPlatformAdminId = platformAdminId;
                registration.ProcessedAt = now;
                registration.UpdatedAt = now;

                _registrationRepository.Update(registration);

                // 6. Save + Commit
                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }



        public async Task RejectRegistrationAsync(Guid registrationId)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var registration =
                    await _registrationRepository.GetByIdForUpdateAsync(
                        registrationId);

                if (registration == null)
                {
                    throw new NotFoundException(
                        "Không tìm thấy đơn đăng ký.");
                }

                if (registration.Status != ServiceRegistrationStatus.Pending)
                {
                    throw new BadRequestException(
                        "Đơn đăng ký không ở trạng thái Pending.");
                }

                var now = DateTime.UtcNow;

                registration.Status = ServiceRegistrationStatus.Rejected;
                registration.ProcessedByPlatformAdminId = _currentUser.UserId;
                registration.ProcessedAt = now;
                registration.UpdatedAt = now;

                _registrationRepository.Update(registration);

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }
    }
}