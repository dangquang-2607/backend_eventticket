namespace event_ticket.Models.DTOs.Users
{
    public class ProfileResponseDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PendingEmail { get; set; }
    }
}
