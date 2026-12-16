using Application.Common.Models;
using Application.DTO;
using Application.Features.Handlers.AuthHandler;
using Application.Interfaces.IRepository;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using InfraStructure.Repository;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading;
using static Application.DTO.Auth;

namespace InfraStructure.Repository
{
    public class UserService(
        UserManager<Customer> userManager,
        SignInManager<Customer> signInManager,
        IUnitOfWork unitOfWork,
        IApplicationDbcontext dbContext,
        IOptions<JwtSettings> jwtOptions) : IUserService
    {
        private readonly UserManager<Customer> _userManager = userManager;
        private readonly SignInManager<Customer> _signInManager = signInManager;
        private readonly IUnitOfWork _unitOfWork = unitOfWork;
        private readonly IApplicationDbcontext _dbContext = dbContext;
        private readonly JwtSettings _jwtSettings = jwtOptions.Value;

        public async Task<IdentityResult> Register(Customer registerRequest, string password)
        {
            var result = await _userManager.CreateAsync(registerRequest, password);

            if (result.Succeeded)
            {
                // Assign VISITOR role
                await _userManager.AddToRoleAsync(registerRequest, "VISITOR");

                // Generate OTP
                var otp = new Random().Next(100000, 999999).ToString();

                // Save OTP
                await _unitOfWork.emailOtpRepository.SaveOtpAsync(registerRequest.Id, otp);

                // Send via email
                await _unitOfWork.emailOtpRepository.SendEmailAsync(registerRequest.Email, "Your OTP Code", $"Your OTP is: {otp}");

                // Send via phone (e.g., using Twilio or SMS API)
                await _unitOfWork.emailOtpRepository.SendSmsAsync(registerRequest.PhoneNumber, $"Your OTP is: {otp}");
            }

            return result;
        }

        public async Task<GenericResponse<string>> Login(LoginRequestDto loginRequest)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(loginRequest.Email);
                if (user != null)
                {
                    if (!await _userManager.IsEmailConfirmedAsync(user))
                    {
                        return new GenericResponse<string>
                        {
                            Content = "Error",
                            Success = false,
                            Message = "Please confirm your email first."
                        };
                    }

                    var result = await _signInManager.CheckPasswordSignInAsync(user, loginRequest.Password, false);
                    if (result.Succeeded)
                    {
                        return new GenericResponse<string>
                        {
                            Content = await GenerateJwtTokenAsync(user),
                            Success = true,
                            Message = "Login successful."
                        };
                    }

                    return new GenericResponse<string>
                    {
                        Content = "Error",
                        Success = false,
                        Message = "Please enter a valid password."
                    };
                }

                return new GenericResponse<string>
                {
                    Content = "Error",
                    Success = false,
                    Message = "Please enter valid credentials."
                };
            }
            catch (Exception ex)
            {

                throw;
            }
            
        }

        private async Task<string> GenerateJwtTokenAsync(Customer user)
        {
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("userId", user.Id.ToString())
            };

            var roles = await _userManager.GetRolesAsync(user);
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
            claims.AddRange(roles.Select(role => new Claim("role", role)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: null,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(_jwtSettings.ExpiryDays > 0 ? _jwtSettings.ExpiryDays : 1),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<string> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                var result = await _userManager.DeleteAsync(user);
                return result.Succeeded ? "Account deleted successfully." : "Error while deleting the account.";
            }

            return "User not found.";
        }

        public async Task<string> UpdateUser(Customer updateUserRequest)
        {
            var user = await _userManager.FindByIdAsync(updateUserRequest.Id.ToString());
            if (user != null)
            {
                user.FirstName = updateUserRequest.FirstName;
                user.LastName = updateUserRequest.LastName;
                user.Email = updateUserRequest.Email;

                var result = await _userManager.UpdateAsync(user);
                return result.Succeeded ? "Account information updated successfully." : "Error while updating account data.";
            }

            return "User not found.";
        }

        public async Task<GenericResponse<string>> SendConfirmationEmailAsync(Customer user, string appBaseUrl)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var confirmationLink = $"{appBaseUrl}/confirm-email?userId={user.Id}&token={encodedToken}";

            // TODO: Send confirmationLink via email

            return new GenericResponse<string>
            {
                Success = true,
                Message = "Confirmation email sent.",
                Content = confirmationLink
            };
        }

        public async Task<GenericResponse<string>> ConfirmEmailAsync(int userId, string encodedToken)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
                return new GenericResponse<string> { Success = false, Message = "User not found." };

            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedToken));
            var result = await _userManager.ConfirmEmailAsync(user, token);

            return new GenericResponse<string>
            {
                Success = result.Succeeded,
                Message = result.Succeeded ? "Email confirmed successfully." : "Email confirmation failed."
            };
        }

        public async Task<GenericResponse<string>> SendPasswordResetEmailAsync(string email, string appBaseUrl)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return new GenericResponse<string> { Success = false, Message = "User not found." };

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var resetLink = $"{appBaseUrl}/reset-password?userId={user.Id}&token={encodedToken}";

            // TODO: Send resetLink via email

            return new GenericResponse<string>
            {
                Success = true,
                Message = "Password reset email sent.",
                Content = resetLink
            };
        }

        public async Task<GenericResponse<string>> ResetPasswordAsync(int userId, string encodedToken, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
                return new GenericResponse<string> { Success = false, Message = "User not found." };

            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedToken));
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            return new GenericResponse<string>
            {
                Success = result.Succeeded,
                Message = result.Succeeded ? "Password reset successful." : "Password reset failed."
            };
        }
        public async Task<GenericResponse<string>> ConfirmOtpAsync(ConfirmEmailCommand request, CancellationToken cancellationToken)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return new GenericResponse<string> { Success = false, Message = "User not found." };

            var emailOtp = await _unitOfWork.emailOtpRepository.GetLatestValidOtpAsync(user.Id, request.Otp, cancellationToken);

            if (emailOtp == null || emailOtp.CreatedAt.AddMinutes(5) < DateTime.UtcNow)
            {
                return new GenericResponse<string> { Success = false, Message = "OTP is invalid or expired." };
            }

            if (user.EmailConfirmed)
            {
                return new GenericResponse<string> { Success = false, Message = "Email is already confirmed." };
            }

            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);

            return new GenericResponse<string> { Success = true, Message = "Email confirmed successfully." };
        }

        public async Task<GenericResponse<StoreLoginResponseDto>> StoreLoginAsync(string storeSlug, StoreLoginRequestDto request, CancellationToken cancellationToken = default)
        {
            var targetSlug = string.IsNullOrWhiteSpace(storeSlug) ? "default" : storeSlug.Trim().ToLowerInvariant();

            var tenant = await _dbContext.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.Slug.ToLower() == targetSlug, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = $"Store '{targetSlug}' does not exist."
                };
            }

            if (tenant.Status != TenantStatus.Active)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = $"Store '{tenant.StoreName}' is currently inactive or suspended."
                };
            }

            var user = await _userManager.FindByEmailAsync(request.Email.Trim());
            if (user == null)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = "Invalid credentials."
                };
            }

            if (!await _userManager.IsEmailConfirmedAsync(user))
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = "Please confirm your email first."
                };
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!passwordValid)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = "Invalid credentials."
                };
            }

            var globalRoles = await _userManager.GetRolesAsync(user);
            string tenantRole = string.Empty;

            if (globalRoles.Contains("SuperAdministrator"))
            {
                tenantRole = "SuperAdmin";
            }
            else
            {
                var membership = await _dbContext.TenantUserMemberships
                    .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == user.Id && m.Status == MembershipStatus.Active, cancellationToken);

                if (membership == null)
                {
                    return new GenericResponse<StoreLoginResponseDto>
                    {
                        Success = false,
                        Message = $"Access denied: You do not have an active account or membership in the '{tenant.StoreName}' store."
                    };
                }

                tenantRole = membership.Role;
            }

            var token = await GenerateStoreJwtTokenAsync(user, tenant, tenantRole, globalRoles);

            var settingsDto = tenant.Settings != null ? new TenantSettingsDto
            {
                TenantSettingsId = tenant.Settings.TenantSettingsId,
                TenantId = tenant.Settings.TenantId,
                LogoUrl = tenant.Settings.LogoUrl,
                FaviconUrl = tenant.Settings.FaviconUrl,
                PrimaryColor = tenant.Settings.PrimaryColor,
                AccentColor = tenant.Settings.AccentColor,
                BackgroundColor = tenant.Settings.BackgroundColor,
                BannerImageUrl = tenant.Settings.BannerImageUrl,
                HeroTitle = tenant.Settings.HeroTitle,
                HeroSubtitle = tenant.Settings.HeroSubtitle,
                SupportEmail = tenant.Settings.SupportEmail,
                SupportPhone = tenant.Settings.SupportPhone,
                Currency = tenant.Settings.Currency,
                FreeShippingThreshold = tenant.Settings.FreeShippingThreshold,
                DefaultShippingFee = tenant.Settings.DefaultShippingFee,
                TaxPercentage = tenant.Settings.TaxPercentage
            } : null;

            return new GenericResponse<StoreLoginResponseDto>
            {
                Success = true,
                Message = $"Successfully signed in to {tenant.StoreName}.",
                Content = new StoreLoginResponseDto
                {
                    Token = token,
                    TenantId = tenant.TenantId,
                    StoreSlug = tenant.Slug,
                    StoreName = tenant.StoreName,
                    TenantRole = tenantRole,
                    UserId = user.Id,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    GlobalRoles = globalRoles,
                    Settings = settingsDto
                }
            };
        }

        public async Task<GenericResponse<StoreLoginResponseDto>> StoreRegisterAsync(string storeSlug, StoreRegisterRequestDto request, CancellationToken cancellationToken = default)
        {
            var targetSlug = string.IsNullOrWhiteSpace(storeSlug) ? "default" : storeSlug.Trim().ToLowerInvariant();

            var tenant = await _dbContext.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.Slug.ToLower() == targetSlug, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = $"Store '{targetSlug}' does not exist."
                };
            }

            if (tenant.Status != TenantStatus.Active)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = $"Store '{tenant.StoreName}' is currently inactive."
                };
            }

            var existingUser = await _userManager.FindByEmailAsync(request.Email.Trim());
            Customer customerUser;
            string tenantRole = "StoreCustomer";

            if (existingUser != null)
            {
                var existingMembership = await _dbContext.TenantUserMemberships
                    .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == existingUser.Id, cancellationToken);

                if (existingMembership != null && existingMembership.Status == MembershipStatus.Active)
                {
                    return new GenericResponse<StoreLoginResponseDto>
                    {
                        Success = false,
                        Message = $"An account with email '{request.Email}' already exists in '{tenant.StoreName}'."
                    };
                }

                var passwordValid = await _userManager.CheckPasswordAsync(existingUser, request.Password);
                if (!passwordValid)
                {
                    return new GenericResponse<StoreLoginResponseDto>
                    {
                        Success = false,
                        Message = "An account with this email already exists on the platform. Please enter your existing password to join this store."
                    };
                }

                customerUser = existingUser;
                if (existingMembership != null)
                {
                    existingMembership.Status = MembershipStatus.Active;
                    existingMembership.RevokedAt = null;
                    existingMembership.Role = "StoreCustomer";
                }
                else
                {
                    _dbContext.TenantUserMemberships.Add(new TenantUserMembership
                    {
                        TenantId = tenant.TenantId,
                        UserId = existingUser.Id,
                        Role = "StoreCustomer",
                        Status = MembershipStatus.Active,
                        AssignedAt = DateTime.UtcNow
                    });
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            else
            {
                customerUser = new Customer
                {
                    UserName = request.Email.Trim(),
                    Email = request.Email.Trim(),
                    FirstName = request.FirstName.Trim(),
                    LastName = request.LastName?.Trim(),
                    Address = request.Address.Trim(),
                    PhoneNumber = request.PhoneNumber?.Trim(),
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(customerUser, request.Password);
                if (!createResult.Succeeded)
                {
                    return new GenericResponse<StoreLoginResponseDto>
                    {
                        Success = false,
                        Message = string.Join("; ", createResult.Errors.Select(e => e.Description))
                    };
                }

                await _userManager.AddToRoleAsync(customerUser, "VISITOR");

                _dbContext.TenantUserMemberships.Add(new TenantUserMembership
                {
                    TenantId = tenant.TenantId,
                    UserId = customerUser.Id,
                    Role = "StoreCustomer",
                    Status = MembershipStatus.Active,
                    AssignedAt = DateTime.UtcNow
                });

                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            var globalRoles = await _userManager.GetRolesAsync(customerUser);
            var token = await GenerateStoreJwtTokenAsync(customerUser, tenant, tenantRole, globalRoles);

            var settingsDto = tenant.Settings != null ? new TenantSettingsDto
            {
                TenantSettingsId = tenant.Settings.TenantSettingsId,
                TenantId = tenant.Settings.TenantId,
                LogoUrl = tenant.Settings.LogoUrl,
                FaviconUrl = tenant.Settings.FaviconUrl,
                PrimaryColor = tenant.Settings.PrimaryColor,
                AccentColor = tenant.Settings.AccentColor,
                BackgroundColor = tenant.Settings.BackgroundColor,
                BannerImageUrl = tenant.Settings.BannerImageUrl,
                HeroTitle = tenant.Settings.HeroTitle,
                HeroSubtitle = tenant.Settings.HeroSubtitle,
                SupportEmail = tenant.Settings.SupportEmail,
                SupportPhone = tenant.Settings.SupportPhone,
                Currency = tenant.Settings.Currency,
                FreeShippingThreshold = tenant.Settings.FreeShippingThreshold,
                DefaultShippingFee = tenant.Settings.DefaultShippingFee,
                TaxPercentage = tenant.Settings.TaxPercentage
            } : null;

            return new GenericResponse<StoreLoginResponseDto>
            {
                Success = true,
                Message = $"Registration successful for {tenant.StoreName}.",
                Content = new StoreLoginResponseDto
                {
                    Token = token,
                    TenantId = tenant.TenantId,
                    StoreSlug = tenant.Slug,
                    StoreName = tenant.StoreName,
                    TenantRole = tenantRole,
                    UserId = customerUser.Id,
                    Email = customerUser.Email ?? string.Empty,
                    FirstName = customerUser.FirstName,
                    LastName = customerUser.LastName,
                    GlobalRoles = globalRoles,
                    Settings = settingsDto
                }
            };
        }

        public async Task<GenericResponse<StoreLoginResponseDto>> GetStoreMeAsync(string storeSlug, int userId, CancellationToken cancellationToken = default)
        {
            var targetSlug = string.IsNullOrWhiteSpace(storeSlug) ? "default" : storeSlug.Trim().ToLowerInvariant();

            var tenant = await _dbContext.Tenants
                .IgnoreQueryFilters()
                .Include(t => t.Settings)
                .FirstOrDefaultAsync(t => t.Slug.ToLower() == targetSlug, cancellationToken);

            if (tenant == null)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = $"Store '{targetSlug}' does not exist."
                };
            }

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                return new GenericResponse<StoreLoginResponseDto>
                {
                    Success = false,
                    Message = "User not found."
                };
            }

            var globalRoles = await _userManager.GetRolesAsync(user);
            string tenantRole = string.Empty;

            if (globalRoles.Contains("SuperAdministrator"))
            {
                tenantRole = "SuperAdmin";
            }
            else
            {
                var membership = await _dbContext.TenantUserMemberships
                    .FirstOrDefaultAsync(m => m.TenantId == tenant.TenantId && m.UserId == user.Id && m.Status == MembershipStatus.Active, cancellationToken);

                if (membership == null)
                {
                    return new GenericResponse<StoreLoginResponseDto>
                    {
                        Success = false,
                        Message = $"You are not an active member of '{tenant.StoreName}'."
                    };
                }

                tenantRole = membership.Role;
            }

            var token = await GenerateStoreJwtTokenAsync(user, tenant, tenantRole, globalRoles);

            var settingsDto = tenant.Settings != null ? new TenantSettingsDto
            {
                TenantSettingsId = tenant.Settings.TenantSettingsId,
                TenantId = tenant.Settings.TenantId,
                LogoUrl = tenant.Settings.LogoUrl,
                FaviconUrl = tenant.Settings.FaviconUrl,
                PrimaryColor = tenant.Settings.PrimaryColor,
                AccentColor = tenant.Settings.AccentColor,
                BackgroundColor = tenant.Settings.BackgroundColor,
                BannerImageUrl = tenant.Settings.BannerImageUrl,
                HeroTitle = tenant.Settings.HeroTitle,
                HeroSubtitle = tenant.Settings.HeroSubtitle,
                SupportEmail = tenant.Settings.SupportEmail,
                SupportPhone = tenant.Settings.SupportPhone,
                Currency = tenant.Settings.Currency,
                FreeShippingThreshold = tenant.Settings.FreeShippingThreshold,
                DefaultShippingFee = tenant.Settings.DefaultShippingFee,
                TaxPercentage = tenant.Settings.TaxPercentage
            } : null;

            return new GenericResponse<StoreLoginResponseDto>
            {
                Success = true,
                Message = "User profile fetched successfully.",
                Content = new StoreLoginResponseDto
                {
                    Token = token,
                    TenantId = tenant.TenantId,
                    StoreSlug = tenant.Slug,
                    StoreName = tenant.StoreName,
                    TenantRole = tenantRole,
                    UserId = user.Id,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    GlobalRoles = globalRoles,
                    Settings = settingsDto
                }
            };
        }

        private Task<string> GenerateStoreJwtTokenAsync(Customer user, Tenant tenant, string tenantRole, IList<string> globalRoles)
        {
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("userId", user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim("email", user.Email ?? string.Empty),
                new Claim("tenant_id", tenant.TenantId.ToString()),
                new Claim("tenant_slug", tenant.Slug),
                new Claim("tenant_role", tenantRole)
            };

            foreach (var role in globalRoles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
                claims.Add(new Claim("role", role));
            }

            if (!string.IsNullOrWhiteSpace(tenantRole) && !claims.Any(c => c.Type == ClaimTypes.Role && c.Value == tenantRole))
            {
                claims.Add(new Claim(ClaimTypes.Role, tenantRole));
                claims.Add(new Claim("role", tenantRole));
            }

            if (tenantRole == "StoreAdmin" || tenantRole == "Administrator")
            {
                if (!claims.Any(c => c.Type == ClaimTypes.Role && c.Value == "Administrator"))
                {
                    claims.Add(new Claim(ClaimTypes.Role, "Administrator"));
                    claims.Add(new Claim("role", "Administrator"));
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: null,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(_jwtSettings.ExpiryDays > 0 ? _jwtSettings.ExpiryDays : 7),
                signingCredentials: creds);

            return Task.FromResult(new JwtSecurityTokenHandler().WriteToken(token));
        }

        public async Task<GenericResponse<SuperAdminLoginResponseDto>> SuperAdminLoginAsync(AdminLoginRequestDto request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return new GenericResponse<SuperAdminLoginResponseDto>
                {
                    Success = false,
                    Message = "Email and password are required."
                };
            }

            var user = await _userManager.FindByEmailAsync(request.Email.Trim());
            if (user == null)
            {
                return new GenericResponse<SuperAdminLoginResponseDto>
                {
                    Success = false,
                    Message = "Invalid administrative credentials."
                };
            }

            if (!await _userManager.IsEmailConfirmedAsync(user))
            {
                return new GenericResponse<SuperAdminLoginResponseDto>
                {
                    Success = false,
                    Message = "Administrator account email must be confirmed."
                };
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!passwordValid)
            {
                return new GenericResponse<SuperAdminLoginResponseDto>
                {
                    Success = false,
                    Message = "Invalid administrative credentials."
                };
            }

            var globalRoles = await _userManager.GetRolesAsync(user);
            if (!globalRoles.Contains("SuperAdministrator"))
            {
                return new GenericResponse<SuperAdminLoginResponseDto>
                {
                    Success = false,
                    Message = "Access denied: This portal is strictly restricted to Platform Super Administrators."
                };
            }

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("userId", user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim("email", user.Email ?? string.Empty),
                new Claim("is_super_admin", "true")
            };

            foreach (var role in globalRoles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
                claims.Add(new Claim("role", role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: null,
                claims: claims,
                expires: DateTime.UtcNow.AddDays(_jwtSettings.ExpiryDays > 0 ? _jwtSettings.ExpiryDays : 7),
                signingCredentials: creds);

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            var totalStores = await _dbContext.Tenants.IgnoreQueryFilters().CountAsync(cancellationToken);

            try
            {
                _dbContext.TenantAuditLogs.Add(new TenantAuditLog
                {
                    TenantId = 1,
                    ActorUserId = user.Id,
                    Action = "SUPER_ADMIN_LOGIN",
                    Details = $"Super Admin {user.Email} authenticated successfully.",
                    CreatedAt = DateTime.UtcNow
                });
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Safely proceed even if audit log table is missing or write fails
            }

            return new GenericResponse<SuperAdminLoginResponseDto>
            {
                Success = true,
                Message = "Super Admin authentication successful.",
                Content = new SuperAdminLoginResponseDto
                {
                    Token = tokenString,
                    UserId = user.Id,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Roles = globalRoles,
                    TotalManagedStores = totalStores
                }
            };
        }

        public async Task<GenericResponse<StoreAdminLoginResponseDto>> StoreAdminLoginAsync(StoreAdminLoginRequestDto request, CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return new GenericResponse<StoreAdminLoginResponseDto>
                    {
                        Success = false,
                        Message = "Email and password are required."
                    };
                }

                var user = await _userManager.FindByEmailAsync(request.Email.Trim());
                if (user == null)
                {
                    return new GenericResponse<StoreAdminLoginResponseDto>
                    {
                        Success = false,
                        Message = "Invalid credentials."
                    };
                }

                if (!await _userManager.IsEmailConfirmedAsync(user))
                {
                    return new GenericResponse<StoreAdminLoginResponseDto>
                    {
                        Success = false,
                        Message = "Please confirm your email first."
                    };
                }

                var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
                if (!passwordValid)
                {
                    return new GenericResponse<StoreAdminLoginResponseDto>
                    {
                        Success = false,
                        Message = "Invalid credentials."
                    };
                }

                var globalRoles = await _userManager.GetRolesAsync(user);
                bool isSuperAdmin = globalRoles.Contains("SuperAdministrator");

                var memberships = await _dbContext.TenantUserMemberships
                    .IgnoreQueryFilters()
                    .Include(m => m.Tenant)
                        .ThenInclude(t => t.Settings)
                    .Where(m => m.UserId == user.Id && m.Status == MembershipStatus.Active && (m.Role == "StoreAdmin" || m.Role == "Administrator"))
                    .ToListAsync(cancellationToken);

                var ownedTenants = await _dbContext.Tenants
                    .IgnoreQueryFilters()
                    .Include(t => t.Settings)
                    .Where(t => t.OwnerCustomerId == user.Id && t.Status == TenantStatus.Active)
                    .ToListAsync(cancellationToken);

                var allAssignedTenants = new Dictionary<int, (Tenant Tenant, string Role, bool IsOwner)>();

                foreach (var m in memberships)
                {
                    if (m.Tenant != null && m.Tenant.Status == TenantStatus.Active)
                    {
                        allAssignedTenants[m.TenantId] = (m.Tenant, m.Role, m.Tenant.OwnerCustomerId == user.Id);
                    }
                }

                foreach (var ot in ownedTenants)
                {
                    if (!allAssignedTenants.ContainsKey(ot.TenantId))
                    {
                        allAssignedTenants[ot.TenantId] = (ot, "StoreAdmin", true);
                    }
                }

                if (isSuperAdmin && allAssignedTenants.Count == 0)
                {
                    var allActive = await _dbContext.Tenants.IgnoreQueryFilters().Include(t => t.Settings).Where(t => t.Status == TenantStatus.Active).ToListAsync(cancellationToken);
                    foreach (var t in allActive)
                    {
                        allAssignedTenants[t.TenantId] = (t, "StoreAdmin", false);
                    }
                }

                if (allAssignedTenants.Count == 0)
                {
                    return new GenericResponse<StoreAdminLoginResponseDto>
                    {
                        Success = false,
                        Message = "Access denied: You do not have active Store Administrator privileges for any store."
                    };
                }

                Tenant selectedTenant;
                string selectedRole = "StoreAdmin";

                if (!string.IsNullOrWhiteSpace(request.StoreSlug))
                {
                    var targetSlug = request.StoreSlug.Trim().ToLowerInvariant();
                    var matched = allAssignedTenants.Values.FirstOrDefault(x => x.Tenant.Slug.ToLowerInvariant() == targetSlug);
                    if (matched.Tenant == null)
                    {
                        return new GenericResponse<StoreAdminLoginResponseDto>
                        {
                            Success = false,
                            Message = $"Access denied: You are not assigned as an administrator for the '{request.StoreSlug}' store."
                        };
                    }
                    selectedTenant = matched.Tenant;
                    selectedRole = matched.Role;
                }
                else
                {
                    var primary = allAssignedTenants.Values.First();
                    selectedTenant = primary.Tenant;
                    selectedRole = primary.Role;
                }

                var token = await GenerateStoreJwtTokenAsync(user, selectedTenant, selectedRole, globalRoles);

                var assignedStoreDtos = allAssignedTenants.Values.Select(x => new StoreAdminAssignmentDto
                {
                    TenantId = x.Tenant.TenantId,
                    StoreSlug = x.Tenant.Slug,
                    StoreName = x.Tenant.StoreName,
                    Role = x.Role,
                    IsOwner = x.IsOwner
                }).ToList();

                var settingsDto = selectedTenant.Settings != null ? new TenantSettingsDto
                {
                    TenantSettingsId = selectedTenant.Settings.TenantSettingsId,
                    TenantId = selectedTenant.Settings.TenantId,
                    LogoUrl = selectedTenant.Settings.LogoUrl,
                    FaviconUrl = selectedTenant.Settings.FaviconUrl,
                    PrimaryColor = selectedTenant.Settings.PrimaryColor,
                    AccentColor = selectedTenant.Settings.AccentColor,
                    BackgroundColor = selectedTenant.Settings.BackgroundColor,
                    BannerImageUrl = selectedTenant.Settings.BannerImageUrl,
                    HeroTitle = selectedTenant.Settings.HeroTitle,
                    HeroSubtitle = selectedTenant.Settings.HeroSubtitle,
                    SupportEmail = selectedTenant.Settings.SupportEmail,
                    SupportPhone = selectedTenant.Settings.SupportPhone,
                    Currency = selectedTenant.Settings.Currency,
                    FreeShippingThreshold = selectedTenant.Settings.FreeShippingThreshold,
                    DefaultShippingFee = selectedTenant.Settings.DefaultShippingFee,
                    TaxPercentage = selectedTenant.Settings.TaxPercentage
                } : null;

                try
                {
                    _dbContext.TenantAuditLogs.Add(new TenantAuditLog
                    {
                        TenantId = selectedTenant.TenantId,
                        ActorUserId = user.Id,
                        Action = "STORE_ADMIN_LOGIN",
                        Details = $"Store Admin {user.Email} authenticated into {selectedTenant.StoreName}.",
                        CreatedAt = DateTime.UtcNow
                    });
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
                catch
                {
                    // Safely proceed even if audit log table is missing or write fails
                }

                return new GenericResponse<StoreAdminLoginResponseDto>
                {
                    Success = true,
                    Message = $"Successfully signed in as administrator for {selectedTenant.StoreName}.",
                    Content = new StoreAdminLoginResponseDto
                    {
                        Token = token,
                        UserId = user.Id,
                        Email = user.Email ?? string.Empty,
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        ActiveTenantId = selectedTenant.TenantId,
                        ActiveStoreSlug = selectedTenant.Slug,
                        ActiveStoreName = selectedTenant.StoreName,
                        TenantRole = selectedRole,
                        GlobalRoles = globalRoles,
                        Settings = settingsDto,
                        AssignedStores = assignedStoreDtos
                    }
                };
            }
            catch (Exception ex)
            {
                return new GenericResponse<StoreAdminLoginResponseDto>
                {
                    Success = false,
                    Message = $"Store administration login failed: {ex.Message}"
                };
            }
        }
    }
}
