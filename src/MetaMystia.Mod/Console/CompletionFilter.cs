#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace MetaMystia.ConsoleSystem;

internal static class CompletionFilter
{
    public static List<Suggestion> Apply(List<Suggestion> candidates, string partial)
    {
        var distinct = candidates.GroupBy(s => s.Label, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
        if (distinct.Any(s => s.Label.Equals(partial, StringComparison.OrdinalIgnoreCase))) return [];
        var prefix = distinct.Where(s => s.Label.StartsWith(partial, StringComparison.OrdinalIgnoreCase));
        var contains = distinct.Where(s => !s.Label.StartsWith(partial, StringComparison.OrdinalIgnoreCase)
            && s.Label.Contains(partial, StringComparison.OrdinalIgnoreCase));
        return prefix.Concat(contains).ToList();
    }
}
