
namespace ClassMate.Validation;

public class ValidationResult
{
    public bool IsValid => Errors.Count == 0;

    public List<string> Errors { get; set; } = new();

    public void AddError(string error)
    {
        Errors.Add(error);
    }
}
