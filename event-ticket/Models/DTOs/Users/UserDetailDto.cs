namespace event_ticket.Models.DTOs.Users
{
    public class UserRegistrationHistoryDto
    {
        public int RegistrationId { get; set; }
        public int EventId { get; set; }
        public string EventTitle { get; set; } = default!;
        public string? EventLocation { get; set; }
        public DateTime EventStartTime { get; set; }
        public DateTime EventEndTime { get; set; }
        public string EventStatus { get; set; } = default!;
        public DateTime RegistrationDate { get; set; }
        
        // Thông tin người tham dự
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ContactEmail { get; set; }
        public string? IdentityCard { get; set; }
        public string? Nationality { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public string? Gender { get; set; }
        public DateTime? BirthDate { get; set; }
    }

    public class UserDetailDto : UserResponseDto
    {
        public int TotalEventsAttended { get; set; }
    }
}
