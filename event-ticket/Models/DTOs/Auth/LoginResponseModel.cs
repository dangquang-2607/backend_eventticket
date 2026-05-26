namespace event_ticket.Models.DTOs.Auth
{
    public class LoginResponseModel
    {
        public string? AccessToken { get; set; }
        public string? UserName { get; set; }
        public int ExpiresIn { get; set; }
        public string? Role { get; set; }
        public string? Email { get; set; }
    }
}
