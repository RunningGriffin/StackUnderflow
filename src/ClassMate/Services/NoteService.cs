using ClassMate.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassMate.Services;

// Note Service class handles CRUD operations and communication
// between note components and the database.
public class NoteService
{
    // Each method creates a new scope so that each operation has
    // its own database context.
    private readonly IServiceScopeFactory _scopeFactory;

    public NoteService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    // READ: Get the logged-in user's notes.
    public async Task<List<Note>> GetNotesAsync(string userId)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Sorts notes from newest to oldest. It also will sord by ID in descending order
        // if notes are created at the same time.
        return await db.Notes
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n=> n.Id)
            .ToListAsync();
    }

    // CREATE or UPDATE
    public async Task<bool> SaveNoteAsync(string userId, Note input, int? editingNoteId)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Checks that the user ID and note title are not missing
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(input.Title))
        {
            return false;
        }

        bool ownsCourse = await db.Courses.AnyAsync(c => c.Id == input.CourseId && c.UserId == userId);


        if (!ownsCourse)
        {
            return false;
        }


        // If there is an editing ID, update the existing note.
        // Otherwise, create a new note. Also checks that the
        // existing note belongs to the user.
        if (editingNoteId.HasValue)
        {
            var existing = await db.Notes
                .FirstOrDefaultAsync(n =>
                    n.Id == editingNoteId.Value &&
                    n.UserId == userId);

            if (existing is null)
                return false;

            // Update the existing note with the new values but without
            // changing the creation date.
            existing.Title = input.Title.Trim();
            existing.Content = input.Content;
            existing.CourseId = input.CourseId;
        }
        else
        {
            var note = new Note
            {
                Title = input.Title.Trim(),
                Content = input.Content,
                CourseId = input.CourseId,
                UserId = userId
            };

            db.Notes.Add(note);
        }
        await db.SaveChangesAsync();
        return true;
    }

        // Delete a note
    public async Task<bool> DeleteNoteAsync(int noteId, string userId)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        // Checks to see if the note exists and belongs to the user
        var note = await db.Notes
            .FirstOrDefaultAsync(n =>
                n.Id == noteId &&
                n.UserId == userId);

        if (note is null)
            return false;

        db.Notes.Remove(note);


        await db.SaveChangesAsync();
        return true;
    }


}
