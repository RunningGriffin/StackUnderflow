namespace ClassMate.Services;

// Represents an assignment or study session displayed in the student's calendar
public sealed record ScheduleItem(
    int Id,
    bool IsAssignment,
    string Title,
    string Course,
    string CourseColor,
    string Details,
    DateTime Start,
    DateTime End)
{
    // Determines whether this item occurs on the specified
    // calendar date, including overnight study sessions
    public bool OccursOn(DateTime day)
    {
        var date = day.Date;

        // Treat the end of a timed event as exclusive so a
        // session ending at midnight does not appear the next day
        // Date-based assignments use their start date instead
        var last = End > Start ? End.AddTicks(-1) : Start;

        return Start.Date <= date && date <= last.Date;
    }
}
