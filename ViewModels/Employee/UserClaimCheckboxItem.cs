namespace AFHP_NewsSite.ViewModels.Employee
{
    public class UserClaimCheckboxItem
    {
        //Primary key of the ClaimMaster
        public Guid ClaimId { get; set; }
        public string ClaimType { get; set; } = string.Empty;
        public string ClaimValue { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Description { get; set; } //Adnitional info about the claim for admin
        public bool IsSelected { get; set; }
    }
}
