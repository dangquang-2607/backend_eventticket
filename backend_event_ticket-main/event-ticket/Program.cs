using event_ticket.Repositories;
using event_ticket.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
//Scope buider
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<ITicketTypeRepository, TicketTypeRepository>();
builder.Services.AddScoped<IStatisticsRepository, StatisticsRepository>();
builder.Services.AddTransient<IRegistrationRepository, RegistrationRepository>();
builder.Services.AddTransient<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<ITokenService, TokenService>();
//Swagger builder
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
// Jwt builder
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = builder.Configuration["JwtConfig:Issuer"],
        ValidAudience = builder.Configuration["JwtConfig:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtConfig:Key"])),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        RoleClaimType = ClaimTypes.Role
    };
});
builder.Services.AddAuthorization();
//Email builder
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddAuthorization();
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
