namespace FieldService.Web.Domain;

public enum AssetStatus { Active = 1, Retired = 2 }

public class Tenant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

public class CustomerAccount
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

public class Site
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid CustomerAccountId { get; set; }
    public string Name { get; set; } = "";
    public string TimeZone { get; set; } = "UTC";
    public DateTimeOffset CreatedAt { get; set; }
}

public class ServiceAsset
{
    public Guid Id { get; set; }                 // stable internal ID, never reused
    public Guid TenantId { get; set; }
    public Guid CustomerAccountId { get; set; }  // also the external-tag namespace
    public string ExternalTag { get; set; } = "";
    public string EquipmentType { get; set; } = "";
    public string? Serial { get; set; }
    public Guid CurrentSiteId { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.Active;
    public int Version { get; set; } = 1;        // concurrency token
    public DateTimeOffset CreatedAt { get; set; }
}

public class AssetExternalReference
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AssetId { get; set; }
    public string System { get; set; } = "";
    public string Reference { get; set; } = "";
}

// Append-only: a move closes the open row (sets ValidTo) and adds a new one.
public class AssetLocationHistory
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AssetId { get; set; }
    public Guid SiteId { get; set; }
    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset? ValidTo { get; set; }
    public string Reason { get; set; } = "";
    public string Actor { get; set; } = "";
}

// Append-only: retiring is a status change, never a delete.
public class AssetStatusHistory
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AssetId { get; set; }
    public AssetStatus Status { get; set; }
    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset? ValidTo { get; set; }
    public string Reason { get; set; } = "";
    public string Actor { get; set; } = "";
}