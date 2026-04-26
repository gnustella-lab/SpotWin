using SpotWin.Models;

namespace SpotWin.Services;

internal static class UserFileIndexer
{
    private const int MaxFiles = 15000;

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt",
        ".md",
        ".pdf",
        ".doc",
        ".docx",
        ".xls",
        ".xlsx",
        ".ppt",
        ".pptx",
        ".csv",
        ".json",
        ".xml",
        ".png",
        ".jpg",
        ".jpeg",
        ".gif",
        ".webp",
        ".zip",
        ".7z",
        ".rar",
        ".sln",
        ".csproj",
        ".cs",
        ".ps1",
        ".bat",
        ".cmd",
        ".exe"
    };

    public static IEnumerable<SearchResult> Index(CancellationToken cancellationToken)
    {
        var count = 0;

        foreach (var root in GetIndexedRoots())
        {
            if (count >= MaxFiles || cancellationToken.IsCancellationRequested)
            {
                yield break;
            }

            if (!Directory.Exists(root))
            {
                continue;
            }

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(root, "*.*", new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.System |
                                       FileAttributes.Temporary |
                                       FileAttributes.ReparsePoint
                });
            }
            catch
            {
                continue;
            }

            foreach (var file in files)
            {
                if (count >= MaxFiles || cancellationToken.IsCancellationRequested)
                {
                    yield break;
                }

                if (!SupportedExtensions.Contains(Path.GetExtension(file)))
                {
                    continue;
                }

                string title;
                try
                {
                    title = Path.GetFileName(file);
                }
                catch
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }

                count++;
                yield return new SearchResult(title, file, file, SearchResultKind.File, Path.GetDirectoryName(file));
            }
        }
    }

    private static IEnumerable<string> GetIndexedRoots()
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrWhiteSpace(desktop))
        {
            yield return desktop;
        }

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrWhiteSpace(documents))
        {
            yield return documents;
        }

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            yield return Path.Combine(userProfile, "Downloads");
        }
    }
}

