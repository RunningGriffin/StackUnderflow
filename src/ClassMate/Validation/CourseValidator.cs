
using ClassMate.Data;

namespace ClassMate.Validation;

public class CourseValidator
{
    public ValidationResult Validate(Course course)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(course.Name))
        {
            result.AddError("Course name is required.");
        }
        else if (course.Name.Trim().Length < 3 ||
                 course.Name.Trim().Length > 100)
        {
            result.AddError("Course name must be between 3 and 100 characters.");
        }

        if (!string.IsNullOrWhiteSpace(course.Code) &&
            course.Code.Trim().Length > 20)
        {
            result.AddError("Course code cannot exceed 20 characters.");
        }

        if (!string.IsNullOrWhiteSpace(course.Instructor) &&
            course.Instructor.Trim().Length > 100)
        {
            result.AddError("Instructor name cannot exceed 100 characters.");
        }

        string[] semesters = { "Spring", "Summer", "Fall", "Winter" };

        if (!semesters.Contains(course.Semester))
        {
            result.AddError("Please select a valid semester.");
        }

        if (course.Year < 2000 || course.Year > 2100)
        {
            result.AddError("Year must be between 2000 and 2100.");
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(
                course.Color ?? "",
                "^#[0-9A-Fa-f]{6}$"))
        {
            result.AddError("Please select a valid course color.");
        }

        return result;
    }
}
