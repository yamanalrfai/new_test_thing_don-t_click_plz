using FluentValidation;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using SafeDrive.Core.Storage;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Security;
using SafeDrive.Infra.Service;
using SafeDrive.Infra.Storage;
//using SafeDrive.API.Hubs;
using System.Text;
using SafeDrive.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));


builder.Services.AddValidatorsFromAssemblyContaining<
    ScheduleCoachingDtoValidator>();

// Repositories
builder.Services.AddScoped<
    IVehicleRepository,
    VehicleRepository>();

builder.Services.AddScoped<
    ITripRepository,
    TripRepository>();

builder.Services.AddScoped<
    ICoachingSessionRepository,
    CoachingSessionRepository>();

builder.Services.AddScoped<
    INotificationRepository,
    NotificationRepository>();

builder.Services.AddScoped<
    IScoreHistoryRepository,
    ScoreHistoryRepository>();

builder.Services.AddScoped<
IUserRepository,
    UserRepository>();

builder.Services.AddScoped<
    IRoleRepository,
    RoleRepository>();

builder.Services.AddScoped<
    IScoreRuleRepository,
    ScoreRulesRepository>();

builder.Services.AddScoped<
    IDrivingEventRepository,
    DrivingEventRepository>();

builder.Services.AddScoped<
    IDashboardKpiRepository,
    DashboardKpiRepository>();


// Services
builder.Services.AddScoped<
    IVehicleService,
    VehicleService>();

builder.Services.AddScoped<
    ITripService,
    TripService>();

builder.Services.AddScoped<
    ICoachingService,
    CoachingService>();

builder.Services.AddScoped<IDrivingEventDisputeService, DrivingEventDisputeService>();

builder.Services.AddScoped<
    INotificationService,
    NotificationService>();

builder.Services.AddScoped<
    IReportService,
    ReportService>();

builder.Services.AddScoped<
    IUserService,
    UserService>();

builder.Services.AddScoped<
    IScoreRuleService,
    ScoreRuleService>();


builder.Services.AddSingleton<IImageService>(
    _ => new ProfilePhotoStorage(
        builder.Environment.WebRootPath ??
        Path.Combine(
            builder.Environment.ContentRootPath,
            "wwwroot")));


builder.Services.AddScoped<
    IDrivingEventPublisher,
    NoOpDrivingEventPublisher>();

builder.Services.AddScoped<
    IDrivingEventService,
    DrivingEventService>();

//Validators
builder.Services.AddScoped<
    IValidator<ChangeUserRoleDto>,
    ChangeUserRoleDtoValidator>();

builder.Services.AddScoped<
    IValidator<ChangeUserStatusDto>,
    ChangeUserStatusDtoValidator>();


// SignalR
builder.Services.AddSignalR();
//builder.Services.AddScoped<ILiveEventNotifierRepository, SignalRLiveEventNotifier>();
// Authentication
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();

var JWT = builder.Configuration.GetSection("jwt").Get<JWTsetting>();

builder.Services.Configure<JWTsetting>(
    builder.Configuration.GetSection("jwt"));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(option =>
    {
        option.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = JWT!.Issuer,
            ValidAudience = JWT.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(JWT.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        option.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(token) &&
                    ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    ctx.Token = token;
                }

                return Task.CompletedTask;
            }
        };
    });


builder.Services.AddAuthorization();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SafeDrive API",
        Version = "v1",
        Description = "Fleet Safety and Driver Monitoring System API built with ASP.NET Core 10"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter the JWT token from /api/Auth/login"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});


// Scoring and Dashboard
builder.Services.AddScoped<
    IScoringService,
    ScoringService>();

builder.Services.AddScoped<
    IDashboardService,
    DashboardService>();

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "SafeDrive API v1");
    });
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();
//app.MapHub<SafetyHub>("/hubs/safety");


app.Run();
