using FluentValidation;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Service;
using SafeDrive.Infra.Data;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidatorsFromAssemblyContaining<
    ScheduleCoachingDtoValidator>();
// Repositories
builder.Services.AddScoped<
    ICoachingSessionRepository,
    CoachingSessionRepository>();

builder.Services.AddScoped<
    INotificationRepository,
    NotificationRepository>();

builder.Services.AddScoped<
    IScoreHistoryRepository,
    ScoreHistoryRepository>();

// Services
builder.Services.AddScoped<
    ICoachingService,
    CoachingService>();

builder.Services.AddScoped<
    INotificationService,
    NotificationService>();

builder.Services.AddScoped<
    IReportService,
    ReportService>();

builder.Services.AddScoped<
    IScoringService,
    ScoringService>();

builder.Services.AddScoped<
    IDashboardService,
    DashboardService>();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
