using System;
using System.Collections.Generic;

namespace Application.DTO
{
    public class StoreLoginRequestDto
    {
        public required string Email { get; set; }
        public required string Password { get; set; }
        public bool RememberMe { get; set; } = false;
    }

    public class StoreLoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string? RefreshToken { get; set; }
        public int TenantId { get; set; }
        public string StoreSlug { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public string TenantRole { get; set; } = string.Empty; // StoreAdmin, StoreSeller, StoreCustomer, SuperAdmin
        public int UserId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public IList<string> GlobalRoles { get; set; } = new List<string>();
        public TenantSettingsDto? Settings { get; set; }
    }

    public class StoreRegisterRequestDto
    {
        public required string FirstName { get; set; }
        public string? LastName { get; set; }
        public required string Email { get; set; }
        public required string Password { get; set; }
        public required string Address { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class StoreAssignRoleDto
    {
        public int? UserId { get; set; }
        public string? Email { get; set; }
        public required string Role { get; set; } // StoreAdmin, StoreSeller, StoreCustomer
    }

    public class TenantMembershipDto
    {
        public int TenantUserMembershipId { get; set; }
        public int TenantId { get; set; }
        public string TenantSlug { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime AssignedAt { get; set; }
        public int? AssignedByUserId { get; set; }
        public string? AssignedByEmail { get; set; }
    }

    public class TenantAuditLogDto
    {
        public int AuditLogId { get; set; }
        public int TenantId { get; set; }
        public string TenantSlug { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public int ActorUserId { get; set; }
        public string ActorEmail { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string? IpAddress { get; set; }
        public string? PreviousStateJson { get; set; }
        public string? NewStateJson { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PagedAuditLogsResultDto
    {
        public List<TenantAuditLogDto> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    }
}
