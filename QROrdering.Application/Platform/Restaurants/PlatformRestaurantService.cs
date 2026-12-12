using QROrdering.Application.Authentication.Interfaces;
using QROrdering.Application.Authorization.Interfaces;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Common.Pagination;
using QROrdering.Application.Exceptions;
using QROrdering.Application.Membership.Interfaces;
using QROrdering.Application.Platform.Restaurants.DTOs.Requests;
using QROrdering.Application.Platform.Restaurants.DTOs.Responses;
using QROrdering.Application.Platform.Restaurants.Interfaces;
using QROrdering.Domain.Entities.Membership;
using QROrdering.Domain.Entities.RestaurantManagement;

namespace QROrdering.Application.Platform.Restaurants
{
    public class PlatformRestaurantService
        : IPlatformRestaurantService
    {
        private readonly IPlatformRestaurantRepository _restaurantRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IRestaurantMemberRepository _restaurantMemberRepository;
        private readonly IMemberRoleRepository _memberRoleRepository;
        private readonly IRestaurantRoleProvisioningService _roleProvisioningService;
        private readonly IUnitOfWork _unitOfWork;

        public PlatformRestaurantService(
            IPlatformRestaurantRepository restaurantRepository,
            IUserRepository userRepository,
            IRoleRepository roleRepository,
            IRestaurantMemberRepository restaurantMemberRepository,
            IMemberRoleRepository memberRoleRepository,
            IRestaurantRoleProvisioningService roleProvisioningService,
            IUnitOfWork unitOfWork)
        {
            _restaurantRepository = restaurantRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _restaurantMemberRepository = restaurantMemberRepository;
            _memberRoleRepository = memberRoleRepository;
            _roleProvisioningService = roleProvisioningService;
            _unitOfWork = unitOfWork;
        }

        public async Task<PagedResponse<PlatformRestaurantResponse>>
            GetRestaurantsAsync(PagedRequest request)
        {
            var totalItems =
                await _restaurantRepository.CountAsync();

            var restaurants =
                await _restaurantRepository.GetPagedAsync(
                    request.Page,
                    request.PageSize);

            var data = restaurants
                .Select(MapToResponse)
                .ToList();

            var totalPages =
                (int)Math.Ceiling(
                    (double)totalItems / request.PageSize);

            return new PagedResponse<PlatformRestaurantResponse>
            {
                Items = data,
                Pagination = new PaginationMeta
                {
                    Page = request.Page,
                    PageSize = request.PageSize,
                    TotalItems = totalItems,
                    TotalPages = totalPages
                }
            };
        }

        public async Task<PlatformRestaurantResponse>
            GetRestaurantByIdAsync(Guid restaurantId)
        {
            var restaurant =
                await _restaurantRepository.GetByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }

            return MapToResponse(restaurant);
        }

        public async Task<PlatformRestaurantResponse>
            CreateRestaurantAsync(CreateRestaurantRequest request)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var restaurant = new Restaurant
                {
                    Id = Guid.NewGuid(),

                    Name = request.Name.Trim(),

                    Address = request.Address.Trim(),

                    PhoneNumber = request.PhoneNumber.Trim(),

                    Email = request.Email
                        .Trim()
                        .ToLowerInvariant(),

                    Description = request.Description?.Trim(),

                    LogoUrl = request.LogoUrl?.Trim(),

                    IsActive = true
                };

                await _restaurantRepository.AddAsync(restaurant);

                await _roleProvisioningService
                    .CreateDefaultRolesAsync(restaurant.Id);

                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();

                return MapToResponse(restaurant);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<PlatformRestaurantResponse>
            UpdateRestaurantAsync(
                Guid restaurantId,
                UpdateRestaurantRequest request)
        {
            var restaurant =
                await _restaurantRepository.GetByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }

            restaurant.Name = request.Name.Trim();

            restaurant.Address = request.Address.Trim();

            restaurant.PhoneNumber = request.PhoneNumber.Trim();

            restaurant.Email = request.Email
                .Trim()
                .ToLowerInvariant();

            restaurant.Description = request.Description?.Trim();

            restaurant.LogoUrl = request.LogoUrl?.Trim();

            await _unitOfWork.SaveChangesAsync();

            return MapToResponse(restaurant);
        }

        public async Task ActivateRestaurantAsync(Guid restaurantId)
        {
            var restaurant =
                await _restaurantRepository.GetByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }

            if (restaurant.IsActive)
            {
                throw new BadRequestException(
                    "Nhà hàng đang ở trạng thái hoạt động.");
            }

            restaurant.IsActive = true;

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeactivateRestaurantAsync(Guid restaurantId)
        {
            var restaurant =
                await _restaurantRepository.GetByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new NotFoundException(
                    "Không tìm thấy nhà hàng.");
            }

            if (!restaurant.IsActive)
            {
                throw new BadRequestException(
                    "Nhà hàng đã ở trạng thái ngừng hoạt động.");
            }

            restaurant.IsActive = false;

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task AssignOwnerAsync(
            Guid restaurantId,
            AssignRestaurantOwnerRequest request)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                // 1. Kiểm tra nhà hàng
                var restaurant =
                    await _restaurantRepository.GetByIdAsync(
                        restaurantId);

                if (restaurant == null)
                {
                    throw new NotFoundException(
                        "Không tìm thấy nhà hàng.");
                }

                if (!restaurant.IsActive)
                {
                    throw new BadRequestException(
                        "Không thể gán Owner cho nhà hàng đang ngừng hoạt động.");
                }

                // 2. Kiểm tra User
                var user =
                    await _userRepository.GetByIdAsync(
                        request.UserId);

                if (user == null)
                {
                    throw new NotFoundException(
                        "Không tìm thấy tài khoản người dùng.");
                }

                if (!user.IsActive)
                {
                    throw new BadRequestException(
                        "Tài khoản người dùng đã bị vô hiệu hóa.");
                }

                // 3. Kiểm tra Membership đã tồn tại
                var existingMember =
                    await _restaurantMemberRepository
                        .GetByUserIdAndRestaurantIdAsync(
                            request.UserId,
                            restaurantId);

                if (existingMember != null)
                {
                    throw new BadRequestException(
                        "Người dùng đã tồn tại trong nhà hàng.");
                }

                // 4. Tìm Role Admin của nhà hàng
                var adminRole =
                    await _roleRepository
                        .GetActiveAdminByRestaurantIdAsync(
                            restaurantId);

                if (adminRole == null)
                {
                    throw new InvalidOperationException(
                        "Nhà hàng chưa được khởi tạo Role Admin.");
                }

                // 5. Tạo RestaurantMember
                var member = new RestaurantMember
                {
                    Id = Guid.NewGuid(),

                    UserId = request.UserId,

                    RestaurantId = restaurantId,

                    IsActive = true
                };

                await _restaurantMemberRepository.AddAsync(member);

                // 6. Gán quyền Admin
                var memberRole = new MemberRole
                {
                    Id = Guid.NewGuid(),

                    RestaurantId = restaurantId,

                    RestaurantMemberId = member.Id,

                    RoleId = adminRole.Id
                };

                await _memberRoleRepository.AddAsync(memberRole);

                // 7. Lưu và Commit
                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        private static PlatformRestaurantResponse MapToResponse(
            Restaurant restaurant)
        {
            return new PlatformRestaurantResponse
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Address = restaurant.Address,
                PhoneNumber = restaurant.PhoneNumber,
                Email = restaurant.Email,
                Description = restaurant.Description,
                LogoUrl = restaurant.LogoUrl,
                IsActive = restaurant.IsActive,
                CreatedAt = restaurant.CreatedAt,
                UpdatedAt = restaurant.UpdatedAt
            };
        }
    }
}