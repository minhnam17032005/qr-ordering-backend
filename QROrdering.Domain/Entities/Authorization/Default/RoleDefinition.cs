namespace QROrdering.Domain.Entities.Authorization.Default
{
    public class RoleDefinition : BaseEntity
    {
        public string Code { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsActive { get; set; }

        // Navigation Properties
        public ICollection<RoleDefinitionPermission> RoleDefinitionPermissions
        { get; set; } = new List<RoleDefinitionPermission>();

        public ICollection<Role> Roles
        { get; set; } = new List<Role>();
    }
}