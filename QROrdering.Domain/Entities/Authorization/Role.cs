using QROrdering.Domain.Entities.Authorization.Default;
using QROrdering.Domain.Entities.Membership;
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Domain.Enums;

namespace QROrdering.Domain.Entities.Authorization
{
    public class Role : BaseEntity
    {
        public Guid RestaurantId { get; set; }

        public Guid? RoleDefinitionId { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsActive { get; set; }

        // Navigation Properties
        public Restaurant Restaurant { get; set; } = null!;

        public RoleDefinition? RoleDefinition { get; set; }

        public ICollection<MemberRole> MemberRoles { get; set; }
            = new List<MemberRole>();

        public ICollection<RolePermission> RolePermissions { get; set; }
            = new List<RolePermission>();
    }
}
