namespace event_ticket.Models.DTOs.Users
{
    public class ProfileResponseDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public string Email { get; set; }
        public string? PendingEmail { get; set; }
    }
}
