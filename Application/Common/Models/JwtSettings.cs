namespace Application.Common.Models
{
    public class JwtSettings
    {
        public const string SectionName = "JwtSettings";
        public string Secret { get; set; } = "THISISMYJSONWEBTOKENSOITSMYCHOICE";
        public string Issuer { get; set; } = "SACHIN";
        public string Audience { get; set; } = "StyleThreadClient";
        public int ExpiryDays { get; set; } = 7;
    }
}
