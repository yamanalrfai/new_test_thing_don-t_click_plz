using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SafeDrive.API.Hubs;
using SafeDrive.API.Jobs;
using SafeDrive.API.Middleware;
using SafeDrive.API.MissionControl;
using SafeDrive.API.Services;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using SafeDrive.Core.Storage;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Email;
using SafeDrive.Infra.Jobs;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Security;
using SafeDrive.Infra.Service;
using SafeDrive.Infra.Storage;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));


var hangfireConnection =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection is missing.");

builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(hangfireConnection)));

builder.Services.AddHangfireServer();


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

builder.Services.AddScoped<
    IWeeklyScorecardRepository,
    WeeklyScorecardRepository>();

builder.Services.AddScoped<
    IBadgeRepository,
    BadgeRepository>();

builder.Services.AddScoped<
    IDriverBadgeRepository,
    DriverBadgeRepository>();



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

builder.Services.AddScoped<
    IDrivingEventDisputeService, 
    DrivingEventDisputeService>();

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

builder.Services.AddScoped<
    IWeeklyScorecardService,
    WeeklyScorecardService>();

builder.Services.AddScoped<WeeklyScorecardJob>();
builder.Services.AddScoped<NightlyScoreRecalculationJob>();
builder.Services.AddScoped<HighRiskFlaggingJob>();
builder.Services.AddScoped<BadgeEvaluationJob>();


builder.Services.AddSingleton<IImageService>(
    _ => new ProfilePhotoStorage(
        builder.Environment.WebRootPath ??
        Path.Combine(
            builder.Environment.ContentRootPath,
            "wwwroot")));

builder.Services.AddScoped<
    IDrivingEventPublisher,
    SignalRDrivingEventPublisher>();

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

builder.Services.AddScoped<
    IValidator<DriverScorecardFilterDto>,
    DriverScorecardFilterDtoValidator>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PasswordRecoveryQueue>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<PasswordRecoveryQueue>());
var allowDevelopmentSmtp = builder.Environment.IsDevelopment();
builder.Services.AddOptions<PasswordRecoveryOptions>()
    .BindConfiguration("PasswordRecovery")
    .Validate(o =>
    {
        if (!Uri.TryCreate(
            o.ResetPasswordUrl,
            UriKind.Absolute,
            out var url))
        {
            return false;
        }

        var secureUrl = url.Scheme == Uri.UriSchemeHttps;

        var localDevelopmentUrl =
            builder.Environment.IsDevelopment() &&
            url.Scheme == Uri.UriSchemeHttp &&
            url.IsLoopback;

        return (secureUrl || localDevelopmentUrl)
            && url.UserInfo.Length == 0
            && url.Fragment.Length == 0;
    }, "Configure a valid password reset URL.")
    .Validate<Microsoft.Extensions.Options.IOptions<SmtpSettings>>((options, smtp) =>
        !string.IsNullOrWhiteSpace(smtp.Value.Host) && smtp.Value.Port is > 0 and <= 65535
        && System.Net.Mail.MailAddress.TryCreate(smtp.Value.FromAddress, out _)
        && (allowDevelopmentSmtp || smtp.Value.Security is
            MailKit.Security.SecureSocketOptions.StartTls or MailKit.Security.SecureSocketOptions.SslOnConnect),
        "Configure SMTP host, port, sender and required TLS for password recovery.");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("password-recovery", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddScoped<IPasswordRecoveryService, PasswordRecoveryService>();

builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

builder.Services.AddScoped<IPasswordResetEmailSender, MailKitPasswordResetEmailSender>();


// Audit log
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserAccessor, SafeDrive.API.Services.CurrentUserAccessor>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();

// Email (SMTP settings come from the "Smtp" section of appsettings)
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection(SmtpSettings.SectionName));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<WeeklyScorecardEmailJob>();
builder.Services.AddScoped<NotificationEmailJob>();

// SignalR
builder.Services.AddSignalR();
//builder.Services.AddScoped<IDrivingEventPublisher, SignalRLiveEventNotifier>();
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
            OnTokenValidated = JwtVersionValidation.ValidateAsync,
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



builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("HangfireAdmin", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin"));
});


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
    IDriverLeaderboardService,
    DriverLeaderboardService>();

builder.Services.AddScoped<
    IBadgeService,
    BadgeService>();

builder.Services.AddScoped<
    IDashboardService,
    DashboardService>();

// Add services to the container.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
        policy
            .WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddControllers();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Mission Control
builder.Services.Configure<MissionControlOptions>(
    builder.Configuration.GetSection("MissionControl"));

builder.Services.AddHttpClient("MissionSimulator", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<MissionControlStore>();

builder.Services.AddHostedService<MissionControlWorker>();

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
app.UseRouting();
app.UseCors("AngularClient");
app.UseRateLimiter();

app.UseAuthentication(); app.UseMiddleware<MustChangePasswordMiddleware>();

app.UseAuthorization();


app.MapControllers();
app.MapHub<SafetyHub>("/hubs/safety");

app.MapHangfireDashboardWithAuthorizationPolicy(
    "HangfireAdmin");

// Weekly Scorecard Scheduling
var recurringJobs =
    app.Services.GetRequiredService<IRecurringJobManager>();

const string weeklyScorecardJobId = "weekly-scorecards";
const string nightlyScoreRecalculationJobId = "nightly-score-recalculation";

recurringJobs.AddOrUpdate<NightlyScoreRecalculationJob>(
    nightlyScoreRecalculationJobId,
    job => job.ExecuteAsync(),
    Cron.Daily(0),
    new RecurringJobOptions
    {
        TimeZone = TimeZoneInfo.Utc
    });

var enableWeeklyScorecards =
    app.Configuration.GetValue<bool>(
        "BackgroundJobs:EnableWeeklyScorecards");

if (enableWeeklyScorecards)
{
    var jordanTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(
            "Asia/Amman");

    recurringJobs.AddOrUpdate<WeeklyScorecardJob>(
        weeklyScorecardJobId,
        job => job.ExecuteAsync(),
        Cron.Weekly(DayOfWeek.Sunday, 8),
        new RecurringJobOptions
        {
            TimeZone = jordanTimeZone
        });
}
else
{
    recurringJobs.RemoveIfExists(
        weeklyScorecardJobId);
}

app.Run();

