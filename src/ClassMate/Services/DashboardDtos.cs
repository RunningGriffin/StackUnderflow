using ClassMate.Data;
namespace ClassMate.Services;

// DTOs to model the data we will need to show on the dashboard component.
public sealed record CourseProgress(int CourseId, string Name, string Color, string Semester, int Year, int AssignmentsDone, int AssignmentsTotal)
{
    public int Percent => AssignmentsTotal > 0 ? AssignmentsDone * 100 / AssignmentsTotal : 0;
}
public sealed record AssignmentItem(int Id, string Title, string CourseName, Priority Priority, bool Completed, DateTime DueDate);

public sealed record WeeklyGoal(double Achieved, double Goal);
public sealed record DashboardSummary(List<CourseProgress> Courses, List<AssignmentItem> DueToday, List<AssignmentItem> DueIn7Days, WeeklyGoal Goal);