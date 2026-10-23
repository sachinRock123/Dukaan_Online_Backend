using System.Collections.Generic;

namespace Application.Features.Returns.DTOs
{
    public class CreateReturnRequestDto
    {
        public int OrderId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? CustomerNotes { get; set; }
        public string? ProofImageUrl { get; set; }
        public int ReturnType { get; set; } = 1; // 1: Refund, 2: Exchange
        public string? ExchangeSizeRequested { get; set; }
        public List<CreateReturnItemDto> Items { get; set; } = [];
    }

    public class CreateReturnItemDto
    {
        public int OrderItemId { get; set; }
        public int? ProductVariantId { get; set; }
        public int Quantity { get; set; } = 1;
    }
}
