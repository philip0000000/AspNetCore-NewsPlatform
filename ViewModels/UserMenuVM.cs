namespace AFHP_NewsSite.ViewModels
{
    public class UserMenuVM
    {
        public bool IsAuthenticated { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsEditor { get; set; }
        public bool IsWriter { get; set; }
        public bool IsPrivilegedUser { get; set; }
        public bool HasSubscription { get; set; }
        public bool CanSubscribe { get; set; }
    }
}
