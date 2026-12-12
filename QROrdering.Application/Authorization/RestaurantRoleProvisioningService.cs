using QROrdering.Application.Authorization.Interfaces;
using QROrdering.Domain.Entities.Authorization;
using QROrdering.Domain.Entities.Authorization.Default;

namespace QROrdering.Application.Authorization
{
    public class RestaurantRoleProvisioningService
        : IRestaurantRoleProvisioningService
    {
        private readonly IRoleDefinitionRepository _roleDefinitionRepository;
        private readonly IRoleRepository _roleRepository;

        public RestaurantRoleProvisioningService(
            IRoleDefinitionRepository roleDefinitionRepository,
            IRoleRepository roleRepository)
        {
            _roleDefinitionRepository = roleDefinitionRepository;
            _roleRepository = roleRepository;
        }

        public async Task<Guid> CreateDefaultRolesAsync(
            Guid restaurantId)
        {
            var roleDefinitions =
                await _roleDefinitionRepository
                    .GetActiveWithPermissionsAsync();

            var adminDefinition = roleDefinitions
                .SingleOrDefault(x => x.Code == "ADMIN");

            if (adminDefinition == null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy RoleDefinition ADMIN đang hoạt động.");
            }

            Guid adminRoleId = Guid.Empty;

            foreach (var definition in roleDefinitions)
            {
                var role = new Role
                {
                    Id = Guid.NewGuid(),

                    RestaurantId = restaurantId,

                    RoleDefinitionId = definition.Id,

                    Name = definition.Name,

                    Description = definition.Description,

                    IsActive = true
                };

                foreach (var permission in
                    definition.RoleDefinitionPermissions)
                {
                    role.RolePermissions.Add(
                        new RolePermission
                        {
                            RoleId = role.Id,

                            PermissionId = permission.PermissionId
                        });
                }

                await _roleRepository.AddAsync(role);

                if (definition.Code == "ADMIN")
                {
                    adminRoleId = role.Id;
                }
            }

            return adminRoleId;
        }
    }
}