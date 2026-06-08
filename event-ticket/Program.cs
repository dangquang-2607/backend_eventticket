using event_ticket.Configuration;
using event_ticket.Data;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new event_ticket.Utilities.UtcDateTimeConverter());
    });

// Register application services (Repositories, Services, Settings)
builder.Services.AddApplicationServices(builder.Configuration);

// Register Hosted Services
builder.Services.AddHostedService<event_ticket.Services.Implementations.EventStatusUpdaterService>();

// Configure Swagger
builder.Services.AddSwaggerDocumentation();

// Configure JWT Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

var app = builder.Build();

app.UseRouting();

// Config Database
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("DefaultConnection is not configured");
var helper = new DatabaseHelper(connectionString);
await helper.ExecuteSqlFileAsync(Path.Combine(AppContext.BaseDirectory, "Scripts", "create_tables.sql"));

// Seed admin account
await using (var scope = app.Services.CreateAsyncScope())
{
    var adminRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    var adminUser = await adminRepository.GetUserByUserNameAsync("admin");
    
    using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();
    
    // Clean up mangled TicketTypes names/descriptions from database if they exist
    using (var cleanCmd = connection.CreateCommand())
    {
        cleanCmd.CommandText = @"
            UPDATE TicketTypes
            SET Name = CASE 
                WHEN Name LIKE '%VIP%' THEN N'Vé VIP'
                ELSE N'Vé thường'
            END,
            Description = CASE 
                WHEN Name LIKE '%VIP%' THEN N'Vé tham gia hạng VIP với nhiều ưu đãi'
                ELSE N'Vé tham gia hạng thường'
            END
            WHERE Name LIKE N'%Ã%' OR Name LIKE N'%Æ%' OR Name LIKE N'%Â%';
        ";
        await cleanCmd.ExecuteNonQueryAsync();
    }
    
    if (adminUser == null)
    {
        // Tạo admin account với password "123456"
        await adminRepository.RegisterUserAsync("admin", "123456", "admin@example.com");
        
        // Update role thành Organizer và set IsProtected
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE UserAccounts SET Role = 'Organizer', IsProtected = 1 WHERE UserName = 'admin'";
        await command.ExecuteNonQueryAsync();
    }
    else if (!adminUser.IsProtected)
    {
        // Nếu admin đã tồn tại nhưng chưa được protect, thì set protect ngay
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE UserAccounts SET IsProtected = 1 WHERE UserName = 'admin'";
        await command.ExecuteNonQueryAsync();
    }

    // Seed dummy events if none exist
    using var checkCmd = connection.CreateCommand();
    checkCmd.CommandText = "SELECT COUNT(*) FROM Events";
    int eventCount = (int)(await checkCmd.ExecuteScalarAsync() ?? 0);
    if (eventCount == 0)
    {
        // Get admin ID
        using var getIdCmd = connection.CreateCommand();
        getIdCmd.CommandText = "SELECT Id FROM UserAccounts WHERE UserName = 'admin'";
        int adminId = (int)(await getIdCmd.ExecuteScalarAsync() ?? 1);

        using var seedCmd = connection.CreateCommand();
        seedCmd.CommandText = @"
            INSERT INTO Events (Title, Description, Location, StartTime, EndTime, CreatedBy, CreatedAt, Status, MaxAttendees, TicketPrice, RegisteredCount, IsRegistrationOpen)
            VALUES 
            (N'Đại nhạc hội Rock Concert 2026', N'Đại nhạc hội Rock quy tụ nhiều ban nhạc nổi tiếng.', N'Sân vận động Mỹ Đình, Hà Nội', DATEADD(day, 5, GETDATE()), DATEADD(day, 6, GETDATE()), @AdminId, GETDATE(), N'Sắp diễn ra', 5000, 250000, 0, 1),
            (N'Hội thảo Công nghệ Web & Mobile', N'Chia sẻ xu hướng công nghệ mới về Flutter và .NET.', N'Nhà văn hóa Thanh Niên, TP.HCM', DATEADD(day, 10, GETDATE()), DATEADD(day, 11, GETDATE()), @AdminId, GETDATE(), N'Sắp diễn ra', 200, 0, 0, 1)
        ";
        seedCmd.Parameters.AddWithValue("@AdminId", adminId);
        await seedCmd.ExecuteNonQueryAsync();
    }
}

//Swagger app
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
        
    });
}

//Jwt app
app.UseAuthentication();
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();

app.MapControllers(); // Map API Controllers (e.g. InvoicesController, AuthController...)

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
