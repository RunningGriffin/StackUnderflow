using ClassMate.Data;
using Microsoft.EntityFrameworkCore;
namespace ClassMate.Services;

// Retrieves the authenticated student's assignments and
// study sessions for a specified calendar date range
public sealed class ScheduleService(
    IServiceScopeFactory scopeFactory,
    CurrentUser currentUser)
{
    // The Study Sessions form limits sessions to 720 minutes
    // Use this limit when retrieving sessions that may overlap
    // the beginning of the requested calendar period
    private static readonly TimeSpan MaxSessionLength =
        TimeSpan.FromHours(12);

    // Retrieves schedule items within the requested date range
    // The end of the range is exclusive
    public async Task<List<ScheduleItem>> GetItemsAsync(
        DateTime rangeStart,
        DateTime rangeEnd,
        CancellationToken cancellationToken = default)
    {
        // Prevent invalid date ranges from reaching the database
        if (rangeEnd <= rangeStart)
        {
            throw new ArgumentException(
                "The end date must be after the start date.",
                nameof(rangeEnd));
        }

        var userId = await currentUser.GetRequiredUserIdAsync();

        // Use a short-lived database context for this operation
        using var scope = scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Include sessions that begin before the visible period
        // but continue into it, such as overnight study sessions
        var earliestSessionStart =
            rangeStart - MaxSessionLength;

        // Filter by authenticated student and date range
        // Retrieve only the fields needed by the calendar
        var sessions = await db.StudySessions
            .AsNoTracking()
            .Where(session =>
                session.UserId == userId &&
                session.StartTime >= earliestSessionStart &&
                session.StartTime < rangeEnd)
            .Select(session => new
            {
                session.Id,
                session.StartTime,
                session.DurationMinutes,
                CourseName = session.Course.Name,
                CourseColor = session.Course.Color
            })
            .ToListAsync(cancellationToken);

        // Include completed and incomplete assignments so students can review their full academic schedule
        var assignments = await db.Assignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.UserId == userId &&
                assignment.DueDate >= rangeStart &&
                assignment.DueDate < rangeEnd)
            .Select(assignment => new
            {
                assignment.Id,
                assignment.Title,
                assignment.DueDate,
                assignment.Priority,
                assignment.Completed,
                CourseName = assignment.Course.Name,
                CourseColor = assignment.Course.Color
            })
            .ToListAsync(cancellationToken);

        // Allocate enough space for both types of schedule items
        var items = new List<ScheduleItem>(
            sessions.Count + assignments.Count);

        foreach (var session in sessions)
        {
            var end = session.StartTime
                .AddMinutes(session.DurationMinutes);

            // Exclude sessions that finished before or exactly
            // at the beginning of the requested calendar period
            if (end <= rangeStart)
                continue;

            items.Add(new ScheduleItem(
                Id: session.Id,
                IsAssignment: false,
                Title: "Study session",
                Course: session.CourseName,
                CourseColor: session.CourseColor,
                Details:
                    $"{session.StartTime:h:mm tt} \u2013 " +
                    $"{end:h:mm tt} " +
                    $"({FormatDuration(session.DurationMinutes)})",
                Start: session.StartTime,
                End: end));
        }

        foreach (var assignment in assignments)
        {
            // Include priority and completion status in the
            // expandable calendar event details
            var details =
                $"Due {assignment.DueDate:MMM d, yyyy} " +
                $"\u00B7 {assignment.Priority} priority";

            if (assignment.Completed)
                details += " \u00B7 Complete";

            // Assignments are date-based rather than timed events
            items.Add(new ScheduleItem(
                Id: assignment.Id,
                IsAssignment: true,
                Title: assignment.Title,
                Course: assignment.CourseName,
                CourseColor: assignment.CourseColor,
                Details: details,
                Start: assignment.DueDate,
                End: assignment.DueDate));
        }

        // Present events chronologically, with titles providing
        // a consistent secondary sort for matching start times
        return items
            .OrderBy(item => item.Start)
            .ThenBy(item => item.Title)
            .ToList();
    }

    // Converts a session duration into readable hours and minutes
    private static string FormatDuration(int minutes)
    {
        var hours = minutes / 60;
        var rest = minutes % 60;

        return (hours, rest) switch
        {
            (0, _) => $"{rest} min",
            (_, 0) => $"{hours} h",
            _ => $"{hours} h {rest} min"
        };
    }
}
