using SpotWin.Models;

namespace SpotWin.Services;

internal static class AppShortcutIndexer
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".lnk",
        ".appref-ms",
        ".url"
    };

    public static IEnumerable<SearchResult> Index()
    {
        foreach (var root in GetStartMenuRoots())
        {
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
                    AttributesToSkip = FileAttributes.System | FileAttributes.Temporary
                });
            }
            catch
            {
                continue;
            }

            foreach (var file in files)
            {
                if (!SupportedExtensions.Contains(Path.GetExtension(file)))
                {
                    continue;
                }

                var title = Path.GetFileNameWithoutExtension(file);
                if (string.IsNullOrWhiteSpace(title))
                {
                    continue;
                }

                var folder = Path.GetDirectoryName(file) ?? root;
                var subtitle = MakeSubtitle(root, folder);
                yield return new SearchResult(title, subtitle, file, SearchResultKind.Application, folder);
            }
        }
    }

    private static IEnumerable<string> GetStartMenuRoots()
    {
        var currentUserStartMenu = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        if (!string.IsNullOrWhiteSpace(currentUserStartMenu))
        {
            yield return Path.Combine(currentUserStartMenu, "Programs");
        }

        var commonStartMenu = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
        if (!string.IsNullOrWhiteSpace(commonStartMenu))
        {
            yield return Path.Combine(commonStartMenu, "Programs");
        }
    }

    private static string MakeSubtitle(string root, string folder)
    {
        var relative = Path.GetRelativePath(root, folder);
        return relative == "." ? "Aplicativo" : relative;
    }
}

