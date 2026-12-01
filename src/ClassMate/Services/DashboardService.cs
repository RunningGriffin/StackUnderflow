using ClassMate.Data;
using Microsoft.EntityFrameworkCore;


namespace ClassMate.Services;

public class DashboardService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DashboardService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }


    // Method that sets everything the user will see in dashboard.razor.
    public async Task<DashboardSummary> GetSummaryAsync(string userId, DateTime today)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

        today = today.Date;
        var tomorrow = today.AddDays(1);
        var in7days = today.AddDays(8);
        var weekStart = StartOfWeek(today);
        var weekEnd = weekStart.AddDays(7);


        var courses = await db.Courses
        .AsNoTracking()
        .Where(c => c.UserId == userId && !c.IsArchived)
        .OrderBy(c => c.Name)
        .Select(c => new CourseProgress(
            c.Id,
            c.Name,
            c.Color,
            c.Semester,
            c.Year,
            c.Assignments.Count(a => a.Completed),
            c.Assignments.Count()))
        .ToListAsync();

        var dueToday = await db.Assignments
        .AsNoTracking()
        .Where(a => a.UserId == userId &&
                    a.DueDate >= today &&
                    a.DueDate < tomorrow)
        .OrderBy(a => a.Priority)
        .ThenBy(a => a.Title)
        .Select(a => new AssignmentItem(
            a.Id,
            a.Title,
            a.Course.Name,
            a.Priority,
            a.Completed,
            a.DueDate))
            .ToListAsync();

        var dueIn7days = await db.Assignments
        .AsNoTracking()
        .Where(a => a.UserId == userId &&
                    a.DueDate >= tomorrow &&
                    a.DueDate < in7days)
        .OrderBy(a => a.DueDate)
        .ThenBy(a => a.Priority)
        .ThenBy(a => a.Title)
        .Select(a => new AssignmentItem(
            a.Id,
            a.Title,
            a.Course.Name,
            a.Priority,
            a.Completed,
            a.DueDate))
            .ToListAsync();

        var hoursThisWeek = await db.StudyLogs
        .AsNoTracking()
        .Where(s => s.UserId == userId &&
                s.DateOfLog >= weekStart &&
                s.DateOfLog < weekEnd)
        .SumAsync(s => (double?)s.Hours) ?? 0;

        var goalThisWeek = await db.UsersSettings
        .AsNoTracking()
        .Where(s => s.UserId == userId)
        .Select(s => s.HourWeeklyTimeGoal)
        .FirstOrDefaultAsync();

        return new DashboardSummary(courses, dueToday, dueIn7days, new WeeklyGoal(hoursThisWeek, goalThisWeek));
    }

    public static DateTime StartOfWeek(DateTime date)
    {
        int daysSinceMonday = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;

        return date.AddDays(-daysSinceMonday);
    }
}

