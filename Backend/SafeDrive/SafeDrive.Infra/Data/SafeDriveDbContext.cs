using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using UserEntity = SafeDrive.Core.Entities.User.User;
using RoleEntity = SafeDrive.Core.Entities.User.Role;

namespace SafeDrive.Infra.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<SafeDrive.Core.Entities.User.PasswordResetToken>
    PasswordResetTokens => Set<SafeDrive.Core.Entities.User.PasswordResetToken>();
    public DbSet<RoleEntity> Roles => Set<RoleEntity>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<DrivingEvent> DrivingEvents => Set<DrivingEvent>();
    public DbSet<ScoreRule> ScoreRules => Set<ScoreRule>();
    public DbSet<CoachingSession> CoachingSessions => Set<CoachingSession>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DriverScoreHistory> DriverScoreHistories => Set<DriverScoreHistory>();
    public DbSet<CoachingSessionEvent> CoachingSessionEvents => Set<CoachingSessionEvent>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<DriverBadge> DriverBadges => Set<DriverBadge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.UseSeeding((context, _) => SeedDemoData(context));
    }

    private static void SeedDemoData(DbContext context)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        if (!string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
            return;

        // Keep this password local to the developer machine, not in source control.
        var demoPassword = Environment.GetEnvironmentVariable("SAFEDRIVE_DEMO_PASSWORD");
        if (string.IsNullOrWhiteSpace(demoPassword) || demoPassword.Length < 12)
            throw new InvalidOperationException(
                "Demo seeding needs a password. In Package Manager Console, run " +
                "$env:SAFEDRIVE_DEMO_PASSWORD = '<your-local-password>' " +
                "with at least 12 characters, then retry Update-Database.");
        var roles = new Dictionary<string, RoleEntity>();
        foreach (var name in new[] { "Admin", "SafetyManager", "Driver" })
        {
            var role = context.Set<RoleEntity>().SingleOrDefault(r => r.Name == name);
            if (role is null)
            {
                role = new RoleEntity { Name = name };
                context.Set<RoleEntity>().Add(role);
                context.SaveChanges();
            }
            roles[name] = role;
        }

        var ruleDefinitions = new (EventType Type, int Penalty)[]
        {
            (EventType.Speeding, 5),
            (EventType.HarshBraking, 4),
            (EventType.HarshAcceleration, 3),
            (EventType.SharpTurn, 3),
            (EventType.PhoneUse, 10)
        };
        foreach (var (type, penalty) in ruleDefinitions)
        {
            if (!context.Set<ScoreRule>().Any(x => x.EventType == type))
                context.Set<ScoreRule>().Add(new ScoreRule
                {
                    EventType = type,
                    PenaltyPoints = penalty,
                    IsActive = true
                });
        }
        context.SaveChanges();

        var badgeDefinitions = new (string Name, string Description, string Icon)[]
        {
            (BadgeNames.SmoothDriver, "Completed a week of driving with zero harsh braking events.", "shield-check"),
            (BadgeNames.CleanMonth, "Maintained a safety score of 90 or above across 30 days.", "award"),
            (BadgeNames.MostImproved, "Achieved the highest safety score improvement this month.", "trending-up")
        };
        foreach (var (name, description, icon) in badgeDefinitions)
        {
            if (!context.Set<Badge>().Any(b => b.Name == name))
            {
                context.Set<Badge>().Add(new Badge
                {
                    Name = name,
                    Description = description,
                    Icon = icon
                });
            }
        }
        context.SaveChanges();

        // Only hash when one or more seed users actually need to be created.
        string? passwordHash = null;
        var today = DateTime.UtcNow.Date;
        UserEntity GetUser(string email, string fullName, string roleName, int number)
        {
            var existing = context.Set<UserEntity>().SingleOrDefault(u => u.Email == email);
            if (existing is not null) return existing;

            passwordHash ??= BCrypt.Net.BCrypt.HashPassword(demoPassword);
            var user = new UserEntity
            {
                RoleId = roles[roleName].Id,
                FullName = fullName,
                Email = email,
                PhoneNumber = $"+9627{new[] { 9, 8, 7 }[(number - 1) % 3]}{number:0000000}",
                PasswordHash = passwordHash,
                LicenceNumber = roleName == "Driver" ? $"SD-LIC-{number:0000}" : null,
                JoinedAt = today.AddDays(-180),
                IsActive = true,
                Status = UserStatus.Active,
                CurrentScore = null,
                RiskLevel = RiskLevel.NoData,
                MustChangePassword = true
            };
            context.Set<UserEntity>().Add(user);
            context.SaveChanges();
            return user;
        }

        var admin = GetUser("admin@safedrive.test", "SafeDrive Admin", "Admin", 1);
        var managers = new[]
        {
            GetUser("manager1@safedrive.test", "Safety Manager One", "SafetyManager", 2),
            GetUser("manager2@safedrive.test", "Safety Manager Two", "SafetyManager", 3)
        };
        var drivers = Enumerable.Range(1, 12)
            .Select(i => GetUser($"driver{i:00}@safedrive.test", $"Demo Driver {i:00}", "Driver", i + 3))
            .ToArray();

        // Reuse plate numbers on subsequent seed runs.
        var vehicleDefinitions = new (string Plate, string Model, VehicleType Type, int Year)[]
        {
            ("SD-DEMO-001", "Toyota Corolla", VehicleType.Car, 2022),
            ("SD-DEMO-002", "Hyundai Elantra", VehicleType.Car, 2023),
            ("SD-DEMO-003", "Kia Sportage", VehicleType.Car, 2021),
            ("SD-DEMO-004", "Ford Transit", VehicleType.Van, 2022),
            ("SD-DEMO-005", "Mercedes Sprinter", VehicleType.Van, 2020),
            ("SD-DEMO-006", "Isuzu NPR", VehicleType.Truck, 2021),
            ("SD-DEMO-007", "Hyundai Mighty", VehicleType.Truck, 2023),
            ("SD-DEMO-008", "Toyota Hilux", VehicleType.Truck, 2024)
        };
        foreach (var (plate, model, type, year) in vehicleDefinitions)
        {
            if (context.Set<Vehicle>().Any(v => v.PlateNumber == plate)) continue;
            context.Set<Vehicle>().Add(new Vehicle
            {
                PlateNumber = plate,
                Model = model,
                Type = type,
                Year = year,
                IsActive = true
            });
        }
        context.SaveChanges();
        var vehicles = vehicleDefinitions
            .Select(v => context.Set<Vehicle>().Single(x => x.PlateNumber == v.Plate))
            .ToArray();

        // Fourteen trips for each of twelve drivers = 168 completed trips.
        // Avoid reseeding on subsequent Update-Database calls.
        var tripSet = context.Set<Trip>();
        var driverIds = drivers.Select(d => d.Id).ToArray();
        var tripSeedsExist = tripSet.Any(t => t.StartedAt >= today.AddDays(-56)
            && driverIds.Contains(t.DriverId));
        if (!tripSeedsExist)
        {
            var trips = new List<Trip>();
            for (var d = 0; d < drivers.Length; d++)
            {
                for (var j = 0; j < 14; j++)
                {
                    // Spread trips through the past 8 weeks, with deterministic timestamps.
                    var daysAgo = 1 + ((d * 5 + j * 4) % 55);
                    var start = today.AddDays(-daysAgo).AddHours(6 + (j % 10))
                        .AddMinutes(d);
                    var distance = 12m + ((d * 13 + j * 7) % 105);
                    var trip = new Trip
                    {
                        DriverId = drivers[d].Id,
                        VehicleId = vehicles[(d + j) % vehicles.Length].Id,
                        StartedAt = start,
                        EndedAt = start.AddMinutes(25 + ((d * 11 + j * 7) % 95)),
                        DistanceKm = distance,
                        Score = 100m,
                        Status = TripStatus.Completed
                    };
                    trips.Add(trip);
                }
            }
            context.Set<Trip>().AddRange(trips);
            context.SaveChanges();

            // First six drivers are lower-risk; the other six have more serious events.
            var types = ruleDefinitions.Select(x => x.Type).ToArray();
            var penalties = ruleDefinitions.ToDictionary(x => x.Type, x => x.Penalty);
            var events = new List<DrivingEvent>();
            for (var index = 0; index < trips.Count; index++)
            {
                var trip = trips[index];
                var driverIndex = index / 14;
                var risky = driverIndex >= 6;
                var eventCount = risky ? 3 + index % 2 : index % 3;
                var totalPenalty = 0;

                for (var e = 0; e < eventCount; e++)
                {
                    var type = types[(index + e) % types.Length];
                    var severity = risky
                        ? (e == 0 ? SeverityLevel.High : SeverityLevel.Medium)
                        : SeverityLevel.Low;
                    var multiplier = (int)severity;
                    totalPenalty += penalties[type] * multiplier;
                    var reviewStatus = EventReviewStatus.New;
                    string? disputeReason = null;
                    string? reviewNote = null;
                    int? reviewedById = null;
                    DateTime? reviewedAt = null;
                    if (risky && e == 0 && index % 9 == 0)
                    {
                        reviewStatus = EventReviewStatus.Disputed;
                        disputeReason = "Demo dispute: driver requests a review of the event.";
                    }
                    else if (risky && e == 1 && index % 10 == 0)
                    {
                        reviewStatus = EventReviewStatus.Accepted;
                        reviewedById = managers[0].Id;
                        reviewedAt = trip.EndedAt;
                        reviewNote = "Confirmed during demo safety review.";
                    }
                    else if (e == 0 && index % 11 == 0)
                    {
                        reviewStatus = EventReviewStatus.Dismissed;
                        reviewedById = managers[1].Id;
                        reviewedAt = trip.EndedAt;
                        reviewNote = "Demo event dismissed after inspection.";
                        // Dismissed events should not reduce the trip score.
                        totalPenalty -= penalties[type] * multiplier;
                    }

                    events.Add(new DrivingEvent
                    {
                        TripId = trip.Id,
                        Type = type,
                        Severity = severity,
                        SpeedKmh = type == EventType.Speeding ? 115d + (index % 28) : 45d + (index % 45),
                        Latitude = 31.94 + ((index % 30) * 0.003),
                        Longitude = 35.91 + ((index % 30) * 0.003),
                        OccurredAt = trip.StartedAt.AddMinutes(5 + e * 6),
                        ReviewStatus = reviewStatus,
                        DisputeReason = disputeReason,
                        ReviewNote = reviewNote,
                        ReviewedById = reviewedById,
                        ReviewedAt = reviewedAt
                    });
                }
                trip.Score = Math.Max(0m, 100m - totalPenalty);
            }
            context.Set<DrivingEvent>().AddRange(events);
            context.SaveChanges();
        }

        // Calculate distance-weighted current scores for the most recent 30 days.
        var lastThirtyDays = today.AddDays(-30);
        foreach (var driver in drivers)
        {
            var recent = context.Set<Trip>().AsNoTracking()
                .Where(t => t.DriverId == driver.Id && t.Status == TripStatus.Completed
                    && t.StartedAt >= lastThirtyDays)
                .Select(t => new { t.Score, t.DistanceKm }).ToList();
            if (recent.Count == 0)
            {
                // Keep any existing non-seed score rather than overwriting it.
                continue;
            }
            var totalDistance = recent.Sum(t => t.DistanceKm);
            var score = totalDistance > 0
                ? Math.Round(recent.Sum(t => t.Score * t.DistanceKm) / totalDistance, 2)
                : Math.Round(recent.Average(t => t.Score), 2);
            // Do not overwrite scores set by the running scoring service.
            if (driver.CurrentScore is null)
            {
                driver.CurrentScore = score;
                driver.RiskLevel = score >= 80m ? RiskLevel.Low
                    : score >= 60m ? RiskLevel.Medium : RiskLevel.High;
            }
        }
        context.SaveChanges();

        // Daily history (one row per driver/day). Add historical demo observations only if missing.
        foreach (var driver in drivers)
        {
            var completedTrips = context.Set<Trip>().AsNoTracking()
                .Where(t => t.DriverId == driver.Id && t.Status == TripStatus.Completed)
                .OrderBy(t => t.StartedAt)
                .ToList();
            foreach (var group in completedTrips.GroupBy(t => t.StartedAt.Date))
            {
                var date = DateTime.SpecifyKind(group.Key, DateTimeKind.Utc);
                if (context.Set<DriverScoreHistory>()
                    .Any(h => h.DriverId == driver.Id && h.Date == date)) continue;
                var sumDistance = group.Sum(t => t.DistanceKm);
                var score = sumDistance > 0
                    ? Math.Round(group.Sum(t => t.Score * t.DistanceKm) / sumDistance, 2)
                    : Math.Round(group.Average(t => t.Score), 2);
                context.Set<DriverScoreHistory>().Add(new DriverScoreHistory
                {
                    DriverId = driver.Id,
                    Date = date,
                    Score = score,
                    RiskLevel = score >= 80m ? RiskLevel.Low
                        : score >= 60m ? RiskLevel.Medium : RiskLevel.High
                });
            }
        }
        context.SaveChanges();

        // Coaching sessions + links to real high-severity driving events.
        if (!context.Set<CoachingSession>().Any(s => driverIds.Contains(s.DriverId)))
        {
            for (var i = 6; i < 12; i++)
            {
                var driver = drivers[i];
                var session = new CoachingSession
                {
                    DriverId = driver.Id,
                    ManagerId = managers[i % managers.Length].Id,
                    ScheduledAt = today.AddDays(i % 3 == 0 ? -2 : 3 + i),
                    Topic = i % 2 == 0 ? "Speed management and safe braking"
                        : "Reducing distraction and aggressive driving",
                    Status = i % 3 == 0 ? CoachingStatus.Completed : CoachingStatus.Scheduled,
                    Notes = "Demo coaching session for recurring high-severity events."
                };
                context.Set<CoachingSession>().Add(session);
                context.SaveChanges();

                var driverTripIds = context.Set<Trip>()
                    .Where(t => t.DriverId == driver.Id)
                    .Select(t => t.Id).ToArray();
                var highEvent = context.Set<DrivingEvent>()
                    .Where(e => e.Severity == SeverityLevel.High
                        && driverTripIds.Contains(e.TripId))
                    .OrderByDescending(e => e.OccurredAt)
                    .FirstOrDefault();
                if (highEvent is not null)
                {
                    context.Set<CoachingSessionEvent>().Add(new CoachingSessionEvent
                    {
                        CoachingSessionId = session.Id,
                        DrivingEventId = highEvent.Id
                    });
                    context.SaveChanges();
                }
            }
        }

        // Notifications for every demo driver and the two managers; avoid duplicates by title.
        foreach (var driver in drivers)
        {
            const string title = "SafeDrive demo scorecard";
            if (context.Set<Notification>().Any(n => n.UserId == driver.Id && n.Title == title))
                continue;
            context.Set<Notification>().Add(new Notification
            {
                UserId = driver.Id,
                Title = title,
                Message = "Your driving scorecard and recent safety events are ready.",
                Link = "/driver/dashboard",
                IsRead = false,
                CreatedAt = today.AddHours(9)
            });
        }
        foreach (var manager in managers)
        {
            const string title = "SafeDrive demo fleet overview";
            if (context.Set<Notification>().Any(n => n.UserId == manager.Id && n.Title == title))
                continue;
            context.Set<Notification>().Add(new Notification
            {
                UserId = manager.Id,
                Title = title,
                Message = "Review fleet events, disputed incidents and driver coaching sessions.",
                Link = "/safety-manager/dashboard",
                IsRead = false,
                CreatedAt = today.AddHours(9)
            });
        }
        context.SaveChanges();
    }
}
