using Application.DTO;
using static Application.DTO.Auth;
using Application.Interfaces.IRepository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace WebApi.Controllers.Admin
{
    [Route("api/admin/auth")]
    [ApiController]
    public class AdminAuthController(IUserService _userService) : ControllerBase
    {
        [HttpPost("super-admin-login")]
        public async Task<IActionResult> SuperAdminLogin([FromBody] AdminLoginRequestDto request, CancellationToken cancellationToken)
        {
            var result = await _userService.SuperAdminLoginAsync(request, cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Access denied"))
                {
                    return StatusCode(StatusCodes.Status403Forbidden, result);
                }
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpPost("store-admin-login")]
        public async Task<IActionResult> StoreAdminLogin([FromBody] StoreAdminLoginRequestDto request, CancellationToken cancellationToken)
        {
            var result = await _userService.StoreAdminLoginAsync(request, cancellationToken);
            if (!result.Success)
            {
                if (result.Message != null && result.Message.Contains("Access denied"))
                {
                    return StatusCode(StatusCodes.Status403Forbidden, result);
                }
                return BadRequest(result);
            }
            return Ok(result);
        }

        [Authorize(Roles = "SuperAdministrator")]
        [HttpGet("super-admin/me")]
        public IActionResult SuperAdminMe()
        {
            var userIdStr = User.FindFirst("userId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = User.FindFirst("email")?.Value ?? User.FindFirst(ClaimTypes.Email)?.Value;

            return Ok(new GenericResponse<object>
            {
                Success = true,
                Message = "Super Admin session active.",
                Content = new
                {
                    UserId = userIdStr,
                    Email = email,
                    Role = "SuperAdministrator"
                }
            });
        }
    }
}
