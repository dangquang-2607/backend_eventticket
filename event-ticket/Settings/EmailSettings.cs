namespace event_ticket.Settings
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; } = default!;
        public int SmtpPort { get; set; }
        public string SmtpUsername { get; set; } = default!;
        public string SmtpPassword { get; set; } = default!;
        public string SenderEmail { get; set; } = default!;
        public string SenderName { get; set; } = default!;
    }
}
