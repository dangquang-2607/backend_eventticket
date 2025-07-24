namespace event_ticket.Models.Auth
{
    public class RegisterRequestModel
    {
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}