using event_ticket.Configuration;
using event_ticket.Data;
using event_ticket.Repositories.Interfaces;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register application services (Repositories, Services, Settings)
builder.Services.AddApplicationServices(builder.Configuration);

// Configure Swagger
builder.Services.AddSwaggerDocumentation();

// Configure JWT Authentication
builder.Services.AddJwtAuthentication(builder.Configuration);

var app = builder.Build();

app.UseRouting();

// Config Database
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var helper = new DatabaseHelper(connectionString);
await helper.ExecuteSqlFileAsync(Path.Combine(AppContext.BaseDirectory, "Scripts", "create_tables.sql"));

// Seed admin account
await using (var scope = app.Services.CreateAsyncScope())
{
    var adminRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    var adminUser = await adminRepository.GetUserByUserNameAsync("admin");
    
    using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();
    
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
