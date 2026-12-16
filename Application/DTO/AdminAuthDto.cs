using System;
using System.Collections.Generic;

namespace Application.DTO
{
    public class AdminLoginRequestDto
    {
        public required string Email { get; set; }
        public required string Password { get; set; }
    }

    public class SuperAdminLoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public IList<string> Roles { get; set; } = new List<string>();
        public int TotalManagedStores { get; set; }
    }

    public class StoreAdminLoginRequestDto
    {
        public required string Email { get; set; }
        public required string Password { get; set; }
        public string? StoreSlug { get; set; }
    }

    public class StoreAdminAssignmentDto
    {
        public int TenantId { get; set; }
        public string StoreSlug { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsOwner { get; set; }
    }

    public class StoreAdminLoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public int ActiveTenantId { get; set; }
        public string ActiveStoreSlug { get; set; } = string.Empty;
        public string ActiveStoreName { get; set; } = string.Empty;
        public string TenantRole { get; set; } = string.Empty;
        public IList<string> GlobalRoles { get; set; } = new List<string>();
        public TenantSettingsDto? Settings { get; set; }
        public List<StoreAdminAssignmentDto> AssignedStores { get; set; } = new();
    }
}
