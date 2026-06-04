namespace event_ticket.Models.DTOs.Users
{
    public class UserResponseDto
    {
        public int Id { get; set; }
        public string UserName { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string Role { get; set; } = default!;
        public bool IsLocked { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LockedAt { get; set; }
        public bool IsProtected { get; set; }
        public DateTime? LastLoginDate { get; set; }
    }
}
