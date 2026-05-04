using Database_Final.Server.Configuration;
using Database_Final.Server.Features.Auth;
using Database_Final.Server.Features.Common;
using Database_Final.Server.Features.Reports;
using Database_Final.Server.Features.Schedule;
using Database_Final.Server.Features.TimeOff;
using Database_Final.Server.Infrastructure;
using Database_Final.Server.Security;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCors(
    options =>
        options.AddPolicy(
            "DevelopmentClient",
            policy =>
                policy.WithOrigins(
                        "https://localhost:61628",
                        "http://localhost:61628",
                        "https://127.0.0.1:61628",
                        "http://127.0.0.1:61628",
                        "https://localhost:5173",
                        "http://localhost:5173",
                        "https://127.0.0.1:5173",
                        "http://127.0.0.1:5173")
                    .AllowAnyHeader()
                    .AllowAnyMethod()));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Contains("__SET_", StringComparison.Ordinal))
{
    throw new InvalidOperationException(
        "Missing ConnectionStrings:DefaultConnection. Set it via .NET user-secrets or environment variables.");
}

builder.Services.Configure<DevAuthSettings>(
    builder.Configuration.GetSection(DevAuthSettings.SectionName));

builder.Services.AddMySqlDataSource(connectionString);

builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IPasswordVerifier, PasswordVerifier>();
builder.Services.AddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();

builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();

builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();

builder.Services.AddScoped<ITimeOffRepository, TimeOffRepository>();
builder.Services.AddScoped<ITimeOffService, TimeOffService>();

builder.Services.AddScoped<IReportsRepository, ReportsRepository>();

var app = builder.Build();

app.UseDefaultFiles();
app.MapStaticAssets();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("DevelopmentClient");
}

app.UseHttpsRedirection();
app.UseMiddleware<ApiExceptionMiddleware>();

app.MapControllers();
app.MapFallbackToFile("/index.html");

app.Run();
