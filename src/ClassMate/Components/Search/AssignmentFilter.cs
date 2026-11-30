
using ClassMate.Data;

namespace ClassMate.Components.Search;

public class AssignmentFilter
{
    public string SearchText { get; set; } = string.Empty;

    public int? CourseId { get; set; }

    public Priority? SelectedPriority { get; set; }

    // All, Completed, or Pending
    public string Status { get; set; } = "All";

    public bool IsActive =>
        !string.IsNullOrWhiteSpace(SearchText) ||
        CourseId.HasValue ||
        SelectedPriority.HasValue ||
        Status != "All";

    public void Clear()
    {
        SearchText = string.Empty;
        CourseId = null;
        SelectedPriority = null;
        Status = "All";
    }
}
