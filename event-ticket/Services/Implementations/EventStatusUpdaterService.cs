using event_ticket.Models.Entities;
using event_ticket.Repositories.Interfaces;

namespace event_ticket.Services.Implementations
{
    public class EventStatusUpdaterService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EventStatusUpdaterService> _logger;

        public EventStatusUpdaterService(IServiceScopeFactory scopeFactory, ILogger<EventStatusUpdaterService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("EventStatusUpdaterService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await UpdateEventStatusesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing UpdateEventStatusesAsync.");
                }

                // Run every 1 minute
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        private async Task UpdateEventStatusesAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var eventRepository = scope.ServiceProvider.GetRequiredService<IEventRepository>();

            var events = await eventRepository.GetAllAsync();
            var now = DateTime.UtcNow;

            foreach (var evt in events)
            {
                bool updated = false;

                // Close registration if less than 1 day from StartTime
                if (evt.IsRegistrationOpen && now >= evt.StartTime.AddDays(-1))
                {
                    evt.IsRegistrationOpen = false;
                    updated = true;
                    _logger.LogInformation($"Auto-closed registration for Event ID {evt.Id}");
                }

                // Update Status if necessary
                string expectedStatus = "Sắp diễn ra";
                if (now >= evt.StartTime && now <= evt.EndTime)
                {
                    expectedStatus = "Đang diễn ra";
                }
                else if (now > evt.EndTime)
                {
                    expectedStatus = "Đã kết thúc";
                }

                if (evt.Status != expectedStatus)
                {
                    evt.Status = expectedStatus;
                    updated = true;
                    _logger.LogInformation($"Updated Status for Event ID {evt.Id} to '{expectedStatus}'");
                }

                if (updated)
                {
                    await eventRepository.UpdateAsync(evt);
                }
            }
        }
    }
}
