using ClassMate.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassMate.Services;

// Handles retrieving and saving the user's theme preference.
public sealed class ThemeService(
    IServiceScopeFactory scopeFactory,
    CurrentUser currentUser)
{
    // Gets the logged-in user's ID and retrieves their theme.
    public async Task<Theme> GetThemeAsync()
    {
        var userId = await currentUser.GetRequiredUserIdAsync();

        return await GetThemeAsync(userId);
    }

    // Retrieves the theme for the logged-in user.
    public async Task<Theme> GetThemeAsync(string userId)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var settings = await db.UsersSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == userId);

        // Defaults to light mode if no theme is set.
        return settings?.Theme ?? Theme.Light;
    }

    // Saves the theme for the logged-in user.
    public async Task SaveThemeAsync(Theme theme)
    {
        var userId = await currentUser.GetRequiredUserIdAsync();
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var settings = await db.UsersSettings
            .SingleOrDefaultAsync(s => s.UserId == userId);

        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            db.UsersSettings.Add(settings);
        }

        settings.Theme = theme;
        await db.SaveChangesAsync();
    }
}