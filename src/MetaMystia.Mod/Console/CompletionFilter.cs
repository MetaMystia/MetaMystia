#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace MetaMystia.ConsoleSystem;

internal static class CompletionFilter
{
    public static List<Suggestion> Apply(List<Suggestion> candidates, string partial)
    {
        var distinct = candidates.GroupBy(s => (s.Label.ToUpperInvariant(),
                s.InsertText == null || s.InsertText == s.Label ? null : s.InsertText))
            .Select(g => g.First()).ToList();
        var exact = distinct.Where(s => s.Label.Equals(partial, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count > 0 && exact.All(s => s.InsertText == null || s.InsertText == s.Label)) return [];
        var prefix = distinct.Where(s => s.Label.StartsWith(partial, StringComparison.OrdinalIgnoreCase));
        var contains = distinct.Where(s => !s.Label.StartsWith(partial, StringComparison.OrdinalIgnoreCase)
            && s.Label.Contains(partial, StringComparison.OrdinalIgnoreCase));
        return prefix.Concat(contains).ToList();
    }
}
