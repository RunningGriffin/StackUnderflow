using Microsoft.JSInterop;
namespace ClassMate.Services;

// Provides the student's local date and time using the time zone reported by their browser
public sealed class UserClock(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? module;

    // Use UTC until the student's browser time zone is available
    private TimeZoneInfo zone = TimeZoneInfo.Utc;

    public bool IsInitialized { get; private set; }

    public TimeZoneInfo Zone => zone;

    // Use the student's local date rather than the server's date
    public DateTime Today =>
        LocalTime(DateTimeOffset.UtcNow, zone).Date;

    // Converts an instant into the specified time zone.
    public static DateTime LocalTime(
        DateTimeOffset instant,
        TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(instant, zone).DateTime;

    // Reads the browser's time zone after JavaScript interop becomes available. Initialization can be retried if it fails
    public async Task InitializeAsync()
    {
        if (IsInitialized)
            return;

        try
        {
            // Reuse the JavaScript module if it has already been loaded
            module ??= await js.InvokeAsync<IJSObjectReference>(
                "import", "./js/userClock.js");

            var id = await module.InvokeAsync<string?>("getTimeZone");

            if (!string.IsNullOrWhiteSpace(id))
            {
                zone = TimeZoneInfo.FindSystemTimeZoneById(id);
            }

            IsInitialized = true;
        }
        catch (Exception ex) when
            (ex is JSException
                or InvalidOperationException
                or TimeZoneNotFoundException
                or InvalidTimeZoneException)
        {
            // Keep the UTC fallback if browser time zone detection fails
        }
    }

    // Releases the JavaScript module when the service is disposed
    public async ValueTask DisposeAsync()
    {
        if (module is null)
            return;

        try
        {
            await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The Blazor circuit has disconnected
        }
    }
}
