using ClassMate.Data;
using Microsoft.EntityFrameworkCore;

namespace ClassMate.Services;

public sealed class ThemeService(
    IServiceScopeFactory scopeFactory,
    CurrentUser currentUser)
{

    public async Task<Theme> GetThemeAsync()
    {
        var userId = await currentUser.GetRequiredUserIdAsync();

        return await GetThemeAsync(userId);
    }

    public async Task<Theme> GetThemeAsync(string userId)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var settings = await db.UsersSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == userId);

        return settings?.Theme ?? Theme.Light;
    }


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