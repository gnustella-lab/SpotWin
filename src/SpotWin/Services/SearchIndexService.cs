using SpotWin.Models;

namespace SpotWin.Services;

public sealed class SearchIndexService
{
    private static readonly StringComparer PathComparer = StringComparer.OrdinalIgnoreCase;
    private volatile SearchResult[] _items = Array.Empty<SearchResult>();

    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var seenTargets = new HashSet<string>(PathComparer);
            var items = new List<SearchResult>(capacity: 512);

            AddRange(items, SettingsProvider.GetSettings(), seenTargets);
            AddRange(items, AppShortcutIndexer.Index(), seenTargets);
            AddRange(items, UserFileIndexer.Index(cancellationToken), seenTargets);

            _items = items
                .OrderByDescending(DefaultPriority)
                .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
        }, cancellationToken);
    }

    public IReadOnlyList<SearchResult> Search(string query, int limit = 9)
    {
        var items = _items;
        var normalizedQuery = SearchTextNormalizer.Normalize(query);

        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            return items.Take(limit).ToArray();
        }

        var tokens = normalizedQuery
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return items
            .Select(item => new ScoredResult(item, Score(item, normalizedQuery, tokens)))
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Item.Title, StringComparer.CurrentCultureIgnoreCase)
            .Take(limit)
            .Select(result => result.Item)
            .ToArray();
    }

    private static void AddRange(
        List<SearchResult> target,
        IEnumerable<SearchResult> source,
        HashSet<string> seenTargets)
    {
        using var enumerator = source.GetEnumerator();

        while (true)
        {
            SearchResult item;
            try
            {
                if (!enumerator.MoveNext())
                {
                    break;
                }

                item = enumerator.Current;
            }
            catch
            {
                break;
            }

            if (seenTargets.Add(item.LaunchTarget))
            {
                target.Add(item);
            }
        }
    }

    private static int DefaultPriority(SearchResult item)
    {
        return item.Kind switch
        {
            SearchResultKind.Application => 300,
            SearchResultKind.Setting => 200,
            SearchResultKind.File => 100,
            _ => 0
        };
    }

    private static int Score(SearchResult item, string query, string[] tokens)
    {
        var score = DefaultPriority(item);

        if (SearchTextNormalizer.Normalize(item.Title).Equals(query, StringComparison.Ordinal))
        {
            score += 500;
        }

        foreach (var token in tokens)
        {
            var index = item.SearchText.IndexOf(token, StringComparison.Ordinal);
            if (index < 0)
            {
                return 0;
            }

            score += index switch
            {
                0 => 220,
                _ when IsWordStart(item.SearchText, index) => 170,
                _ => 90
            };

            score -= Math.Min(index / 3, 80);
        }

        return score;
    }

    private static bool IsWordStart(string text, int index)
    {
        if (index <= 0)
        {
            return true;
        }

        var previous = text[index - 1];
        return char.IsWhiteSpace(previous) ||
               previous is '-' or '_' or '.' or '/' or '\\';
    }

    private readonly record struct ScoredResult(SearchResult Item, int Score);
}
