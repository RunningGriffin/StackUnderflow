
using ClassMate.Data;

namespace ClassMate.Validation;

public class NoteValidator
{
    public ValidationResult Validate(Note note)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(note.Title))
        {
            result.AddError("Note title is required.");
        }
        else if (note.Title.Trim().Length < 3 ||
                 note.Title.Trim().Length > 100)
        {
            result.AddError("Note title must be between 3 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(note.Content))
        {
            result.AddError("Note content is required.");
        }
        else if (note.Content.Trim().Length < 10 ||
                 note.Content.Length > 5000)
        {
            result.AddError("Note content must be between 10 and 5000 characters.");
        }

        if (note.CourseId <= 0)
        {
            result.AddError("Please select a course.");
        }

        if (string.IsNullOrWhiteSpace(note.UserId))
        {
            result.AddError("User information is required.");
        }

        return result;
    }
}
