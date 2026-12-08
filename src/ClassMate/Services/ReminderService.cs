using System.Text.RegularExpressions;
using ClassMate.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassMate.Services;

// Represents an upcoming assignment deadline or study session
public sealed record Reminder(
    int Id,
    bool IsAssignment,
    string Title,
    string Course,
    string CourseColor,
    DateTime DueAt,
    DateTime? EndsAt,
    TimeSpan TimeUntilDue);

// Contains the student's reminder preference and upcoming reminders
public sealed record ReminderSnapshot(
    double LeadHours,
    List<Reminder> Items);

// Manages student reminder preferences and retrieves upcoming
// assignment deadlines and study sessions
public sealed class ReminderService(
    IServiceScopeFactory scopeFactory,
    CurrentUser currentUser)
{
    public const double DefaultLeadHours = 24;
    public const double MaxLeadHours = 24 * 30;

    // Accept only valid CSS hexadecimal color lengths
    private static readonly Regex HexColor = new(
        @"^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$",
        RegexOptions.Compiled);

    // Retrieves the authenticated student's reminder lead time
    public async Task<double> GetLeadHoursAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetRequiredUserIdAsync();

        // Use a short-lived database context for each operation
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        return await ReadLeadHoursAsync(
            db, userId, cancellationToken);
    }

    // Saves the authenticated student's reminder preference
    public async Task SaveLeadHoursAsync(
        double hours,
        CancellationToken cancellationToken = default)
    {
        // Reject invalid numbers and values outside the supported range
        if (!double.IsFinite(hours) ||
            hours <= 0 ||
            hours > MaxLeadHours)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hours),
                hours,
                "Lead time is out of range.");
        }

        var userId = await currentUser.GetRequiredUserIdAsync();

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Restrict settings to the authenticated student's account
        var settings = await db.UsersSettings
            .SingleOrDefaultAsync(
                item => item.UserId == userId,
                cancellationToken);

        // Create a settings record if the student does not have one yet
        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            db.UsersSettings.Add(settings);
        }

        settings.HourReminderLeadTime = hours;

        await db.SaveChangesAsync(cancellationToken);
    }

    // Retrieves incomplete assignments and upcoming study sessions
    // within the student's selected reminder window
    public async Task<ReminderSnapshot> GetUpcomingAsync(
        DateTimeOffset now,
        TimeZoneInfo zone,
        CancellationToken cancellationToken = default)
    {
        var userId = await currentUser.GetRequiredUserIdAsync();

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var leadHours = await ReadLeadHoursAsync(
            db, userId, cancellationToken);

        var window = TimeSpan.FromHours(leadHours);

        // Calculate the date range using the student's local time zone
        // rather than the cloud server's time zone
        var firstDate = UserClock.LocalTime(now, zone).Date;
        var endDate = UserClock.LocalTime(now + window, zone)
            .Date.AddDays(1);

        // Convert local event times to UTC before comparing them
        // with the current time and selected reminder window
        bool IsUpcoming(
            DateTime localTime,
            out TimeSpan timeUntilDue)
        {
            // During spring-forward, move nonexistent local times
            // forward by the daylight saving time gap
            if (zone.IsInvalidTime(localTime))
            {
                var gap =
                    zone.GetUtcOffset(localTime.AddDays(1)) -
                    zone.GetUtcOffset(localTime.AddDays(-1));

                localTime = localTime.Add(gap);
            }

            // ConvertTimeToUtc uses standard time for ambiguous
            // local times during the fall-back transition
            var utc = TimeZoneInfo.ConvertTimeToUtc(
                localTime, zone);

            timeUntilDue = utc - now.UtcDateTime;

            return timeUntilDue > TimeSpan.Zero &&
                   timeUntilDue <= window;
        }

        // Filter by student and date range in the database
        // Retrieve only the fields required to display reminders
        var sessions = await db.StudySessions
            .AsNoTracking()
            .Where(session =>
                session.UserId == userId &&
                session.StartTime >= firstDate &&
                session.StartTime < endDate)
            .Select(session => new
            {
                session.Id,
                session.StartTime,
                session.DurationMinutes,
                CourseName = session.Course.Name,
                CourseColor = session.Course.Color
            })
            .ToListAsync(cancellationToken);

        // Completed assignments do not need upcoming reminders
        var assignments = await db.Assignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.UserId == userId &&
                !assignment.Completed &&
                assignment.DueDate >= firstDate &&
                assignment.DueDate < endDate)
            .Select(assignment => new
            {
                assignment.Id,
                assignment.Title,
                assignment.DueDate,
                CourseName = assignment.Course.Name,
                CourseColor = assignment.Course.Color
            })
            .ToListAsync(cancellationToken);

        var items = new List<Reminder>(
            sessions.Count + assignments.Count);

        // Study session reminders are based on their scheduled start time
        foreach (var session in sessions)
        {
            if (!IsUpcoming(
                session.StartTime,
                out var timeUntilDue))
            {
                continue;
            }

            items.Add(new Reminder(
                session.Id,
                IsAssignment: false,
                Title: "Study session",
                Course: session.CourseName,
                CourseColor: SafeColor(session.CourseColor),
                DueAt: session.StartTime,
                EndsAt: session.StartTime.AddMinutes(
                    session.DurationMinutes),
                TimeUntilDue: timeUntilDue));
        }

        foreach (var assignment in assignments)
        {
            // Assignments store a due date without a specific time
            // Treat the deadline as 11:59 PM on that local date
            var dueAt = assignment.DueDate.Date
                .AddDays(1)
                .AddMinutes(-1);

            if (!IsUpcoming(dueAt, out var timeUntilDue))
            {
                continue;
            }

            items.Add(new Reminder(
                assignment.Id,
                IsAssignment: true,
                Title: assignment.Title,
                Course: assignment.CourseName,
                CourseColor: SafeColor(assignment.CourseColor),
                DueAt: dueAt,
                EndsAt: null,
                TimeUntilDue: timeUntilDue));
        }

        // Show the most urgent reminders first, using the title
        // as a secondary sort when deadlines are equal
        return new ReminderSnapshot(
            leadHours,
            items.OrderBy(item => item.TimeUntilDue)
                .ThenBy(item => item.Title)
                .ToList());
    }

    // Converts a reminder interval into a readable description
    public static string DescribeLead(double hours)
    {
        if (hours >= 24 && hours % 24 == 0)
        {
            var days = (int)(hours / 24);

            return days == 1
                ? "1 day"
                : $"{days} days";
        }

        return hours == 1
            ? "1 hour"
            : $"{hours:0.##} hours";
    }

    // Use the default reminder interval when no valid preference exists
    private static async Task<double> ReadLeadHoursAsync(
        ApplicationDbContext db,
        string userId,
        CancellationToken cancellationToken)
    {
        var hours = await db.UsersSettings
            .AsNoTracking()
            .Where(settings => settings.UserId == userId)
            .Select(settings => settings.HourReminderLeadTime)
            .FirstOrDefaultAsync(cancellationToken);

        return double.IsFinite(hours) &&
               hours > 0 &&
               hours <= MaxLeadHours
            ? hours
            : DefaultLeadHours;
    }

    // Validate course colors before inserting them into CSS
    // Use a theme-compatible fallback for invalid colors
    private static string SafeColor(string? color) =>
        color is not null && HexColor.IsMatch(color)
            ? color
            : "var(--bs-secondary)";
}