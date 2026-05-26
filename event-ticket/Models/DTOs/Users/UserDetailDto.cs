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
    }

    public class UserDetailDto : UserResponseDto
    {
        public int TotalEventsAttended { get; set; }
    }
}
