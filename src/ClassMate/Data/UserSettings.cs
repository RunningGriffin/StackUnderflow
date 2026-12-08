using Microsoft.EntityFrameworkCore;
namespace ClassMate.Data;
public enum Theme
{
    Light,
    Dark
}

// Ensure each student has only one settings record
[Index(nameof(UserId), IsUnique = true)]
public class UserSettings
{
    public int Id { get; set; }

    public string UserId { get; set; } = "";

    public ApplicationUser User { get; set; } = null!;

    public Theme Theme { get; set; } = Theme.Light;

    // Weekly study goal expressed in hours
    public double HourWeeklyTimeGoal { get; set; }

    // Reminder lead time expressed in hours
    // ReminderService supplies the default when no valid
    // preference has been saved
    public double HourReminderLeadTime { get; set; }
}
