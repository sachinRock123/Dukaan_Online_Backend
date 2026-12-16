namespace Application.Features.Tenants.DTOs
{
    public class SlugAvailabilityResult
    {
        public bool Available { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public string? Message { get; set; }
    }
}
