using System.Diagnostics;

namespace SpotWin.Models;

public enum SearchResultKind
{
    Application,
    File,
    Setting
}

public sealed class SearchResult
{
    public SearchResult(
        string title,
        string subtitle,
        string launchTarget,
        SearchResultKind kind,
        string? keywords = null)
    {
        Title = title;
        Subtitle = subtitle;
        LaunchTarget = launchTarget;
        Kind = kind;
        SearchText = SearchTextNormalizer.Normalize($"{title} {subtitle} {keywords}");
    }

    public string Title { get; }

    public string Subtitle { get; }

    public string LaunchTarget { get; }

    public SearchResultKind Kind { get; }

    public string SearchText { get; }

    public string KindLabel => Kind switch
    {
        SearchResultKind.Application => "App",
        SearchResultKind.File => "Arquivo",
        SearchResultKind.Setting => "Ajuste",
        _ => string.Empty
    };

    public string IconGlyph => Kind switch
    {
        SearchResultKind.Application => "\uECAA",
        SearchResultKind.File => "\uE8A5",
        SearchResultKind.Setting => "\uE713",
        _ => "\uE8A5"
    };

    public bool Launch()
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = LaunchTarget,
                UseShellExecute = true
            };

            var workingDirectory = ResolveWorkingDirectory();
            if (!string.IsNullOrWhiteSpace(workingDirectory))
            {
                startInfo.WorkingDirectory = workingDirectory;
            }

            using var _ = Process.Start(startInfo);

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to launch '{LaunchTarget}': {ex}");
            return false;
        }
    }

    private string? ResolveWorkingDirectory()
    {
        if (LaunchTarget.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var directory = Path.GetDirectoryName(LaunchTarget);
        return string.IsNullOrWhiteSpace(directory) ? null : directory;
    }
}
