namespace FieldService.Web.Domain;

public enum RoleName { TenantAdmin = 1, ServiceCoordinator = 2, Auditor = 3, Technician = 4, CustomerUser = 5 }
public enum ScopeType { Tenant = 1, Customer = 2, Site = 3, Technician = 4 }

public class Technician
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = "";
    public string? PrincipalId { get; set; }     // login identity this technician uses
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}

public class Team
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

public class TeamMember
{
    public Guid TenantId { get; set; }
    public Guid TeamId { get; set; }
    public Guid TechnicianId { get; set; }
}

// A grant is never deleted: revoking sets RevokedAt, so revoked access stays provable.
public class RoleGrant
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string PrincipalId { get; set; } = "";
    public RoleName Role { get; set; }
    public ScopeType ScopeType { get; set; }
    public Guid? CustomerAccountId { get; set; }  // set for Customer and Site scope
    public Guid? SiteId { get; set; }             // set for Site scope
    public Guid? TechnicianId { get; set; }       // set for Technician scope
    public DateTimeOffset GrantedAt { get; set; }
    public string GrantedBy { get; set; } = "";
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
}

// Append-only record of material actions (FS-BR-03).
public class AuditEvent
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public int? EntityVersion { get; set; }
    public Guid? CustomerAccountId { get; set; }  // location scope
    public Guid? SiteId { get; set; }             // location scope
    public string Reason { get; set; } = "";
    public string CorrelationId { get; set; } = "";
}