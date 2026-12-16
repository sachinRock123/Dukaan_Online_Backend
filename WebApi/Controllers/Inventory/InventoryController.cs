using Application.DTO;
using Application.Features.Inventory.Commands;
using Application.Features.Inventory.DTOs;
using Application.Features.Inventory.Queries;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace WebApi.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryController(IMediator mediator) : ControllerBase
    {
        private int? GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("id");
            return int.TryParse(idClaim, out var id) ? id : null;
        }

        [HttpPost("adjust")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> AdjustStock(
            [FromBody] RecordInventoryAdjustmentRequest request,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                return BadRequest(new GenericResponse<InventoryTransactionDto>
                {
                    Success = false,
                    Message = "Adjustment request cannot be null."
                });
            }

            var userId = GetCurrentUserId();
            var response = await mediator.Send(new RecordInventoryAdjustmentCommand(request, userId), cancellationToken);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        [HttpGet("ledger")]
        [Authorize(Roles = "SuperAdministrator,Administrator,Seller,StoreAdmin")]
        public async Task<IActionResult> GetLedger(
            [FromQuery] int? productVariantId,
            [FromQuery] int? productId,
            [FromQuery] InventoryTransactionType? transactionType,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var query = new GetInventoryLedgerQuery(productVariantId, productId, transactionType, pageNumber, pageSize);
            var response = await mediator.Send(query, cancellationToken);
            return Ok(response);
        }
    }
}
