//using Application.Features.Command.BrandCommand;
//using Application.Features.Product.Command;
//using Application.Features.Product.Queries;
using Application.DTO;
using Application.Features.Command;
using Application.Features.Command.GenericCommands;
using Application.Features.Handlers.AuthHandler;
using Application.Features.Queries;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.IRepository;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using static Application.DTO.Auth;

namespace WebApi.Controllers.Product
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(IMediator _mediator, IUserService _userService) : ControllerBase
    {
        [HttpPost("/api/store/{storeSlug}/auth/login")]
        [HttpPost("/api/Customers/login")]
        [HttpPost("/api/Customer/login")]
        public async Task<IActionResult> StoreLogin([FromRoute] string? storeSlug, [FromBody] StoreLoginRequestDto request, CancellationToken cancellationToken)
        {
            var effectiveSlug = !string.IsNullOrWhiteSpace(storeSlug) ? storeSlug : Request.Headers["X-Tenant-Slug"].ToString();
            if (string.IsNullOrWhiteSpace(effectiveSlug)) effectiveSlug = Request.Query["tenant"].ToString();
            if (string.IsNullOrWhiteSpace(effectiveSlug)) effectiveSlug = Request.Query["store"].ToString();
            if (string.IsNullOrWhiteSpace(effectiveSlug)) effectiveSlug = "fashor-boutique";

            var result = await _userService.StoreLoginAsync(effectiveSlug, request, cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpPost("/api/store/{storeSlug}/auth/register")]
        [HttpPost("/api/Customers/register")]
        [HttpPost("/api/Customer/register")]
        public async Task<IActionResult> StoreRegister([FromRoute] string? storeSlug, [FromBody] StoreRegisterRequestDto request, CancellationToken cancellationToken)
        {
            var effectiveSlug = !string.IsNullOrWhiteSpace(storeSlug) ? storeSlug : Request.Headers["X-Tenant-Slug"].ToString();
            if (string.IsNullOrWhiteSpace(effectiveSlug)) effectiveSlug = Request.Query["tenant"].ToString();
            if (string.IsNullOrWhiteSpace(effectiveSlug)) effectiveSlug = Request.Query["store"].ToString();
            if (string.IsNullOrWhiteSpace(effectiveSlug)) effectiveSlug = "fashor-boutique";

            var result = await _userService.StoreRegisterAsync(effectiveSlug, request, cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpGet("/api/store/{storeSlug}/auth/me")]
        public async Task<IActionResult> StoreMe(string storeSlug, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(new GenericResponse<string>
                {
                    Success = false,
                    Message = "Invalid session. Please sign in again."
                });
            }

            var result = await _userService.GetStoreMeAsync(storeSlug, customerId.Value, cancellationToken);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] GenericCreateCommand<CustomerDto, GenericResponse<string>> userData, CancellationToken cancellationToken)
        {
            try
            {
                var response = await _mediator.Send(userData, cancellationToken);
                return Ok(response);
            }
            catch (Exception ex)
            {
                // Handle other errors
                return StatusCode(StatusCodes.Status500InternalServerError, new GenericResponse<string>
                {
                    Success = false,
                    Message = ex.Message,
                    Content = "Error"
                });
            }
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] GenericCreateCommand<LoginRequestDto, GenericResponse<string>> userCredentials, CancellationToken cancellationToken)
        {
            var storeSlug = Request.Headers["X-Tenant-Slug"].ToString();
            if (string.IsNullOrWhiteSpace(storeSlug))
            {
                storeSlug = Request.Query["tenant"].ToString();
            }
            if (string.IsNullOrWhiteSpace(storeSlug))
            {
                storeSlug = Request.Query["store"].ToString();
            }

            if (!string.IsNullOrWhiteSpace(storeSlug))
            {
                var storeResult = await _userService.StoreLoginAsync(storeSlug, new StoreLoginRequestDto
                {
                    Email = userCredentials.Entity.Email,
                    Password = userCredentials.Entity.Password
                }, cancellationToken);

                if (!storeResult.Success)
                {
                    return BadRequest(new GenericResponse<string>
                    {
                        Success = false,
                        Message = storeResult.Message
                    });
                }

                return Ok(new GenericResponse<string>
                {
                    Success = true,
                    Message = storeResult.Message,
                    Content = storeResult.Content?.Token
                });
            }

            return Ok(await _mediator.Send(userCredentials, cancellationToken));
        }

        [Authorize]
        [HttpGet("Me")]
        public async Task<IActionResult> GetCurrentCustomer(CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(new GenericResponse<string>
                {
                    Success = false,
                    Message = "Invalid session. Please sign in again."
                });
            }

            return Ok(await _mediator.Send(new GetCustomerProfileQuery(customerId.Value), cancellationToken));
        }

        [Authorize]
        [HttpPut("me")]
        public async Task<IActionResult> UpdateCurrentCustomer([FromBody] CustomerDto customerDto, CancellationToken cancellationToken)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
            {
                return Unauthorized(new GenericResponse<string>
                {
                    Success = false,
                    Message = "Invalid session. Please sign in again."
                });
            }

            customerDto.CustomerId = customerId.Value;
            return Ok(await _mediator.Send(new GenericUpdateCommand<CustomerDto, GenericResponse<string>>(customerDto), cancellationToken));
        }

        [Authorize(Roles = "SuperAdministrator")]
        [HttpGet]
        public async Task<IActionResult> GetCustomer(CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(new GetAllCustomersQuery(), cancellationToken));

        }
        [Authorize(Roles = "SuperAdministrator")]
        [HttpPut]
        public async Task<IActionResult> UpdateCustomer(GenericUpdateCommand<CustomerDto, GenericResponse<string>> updateProduct, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(updateProduct, cancellationToken));
        }
        [Authorize(Roles = "SuperAdministrator")]
        [HttpDelete("{customerId}")]
        public async Task<IActionResult> DeleteCustomer(GenericDeleteCommand<CustomerDto, GenericResponse<string>> customerId, CancellationToken cancellationToken)
        {
            return Ok(await _mediator.Send(customerId, cancellationToken));
        }
        //[HttpPost("ConfirmEmail")]
        //public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailCommand command) => Ok(await _mediator.Send(command));
        [HttpPost("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailCommand command)
        {
            if (command is null)
                return BadRequest("Command is null");

            return Ok(await _mediator.Send(command));
        }

        [HttpPost("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command) =>
            Ok(await _mediator.Send(command));

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword(ResetPasswordCommand command) =>
            Ok(await _mediator.Send(command));

        [HttpPost("ResendOtp")]
        public async Task<IActionResult> ResendConfirmation(ResendConfirmationEmailCommand command) =>
            Ok(await _mediator.Send(command));

        private int? GetCurrentCustomerId()
        {
            var customerIdValue = User.FindFirst("userId")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(customerIdValue, out var customerId) ? customerId : null;
        }
    }
}
