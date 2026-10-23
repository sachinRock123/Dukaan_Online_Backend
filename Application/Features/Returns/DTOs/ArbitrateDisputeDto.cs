namespace Application.Features.Returns.DTOs
{
    public class ArbitrateDisputeDto
    {
        public string Decision { get; set; } = "Refund"; // "Refund" or "UpholdRejection"
        public string DecisionNotes { get; set; } = string.Empty;
    }
}
