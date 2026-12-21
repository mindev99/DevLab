using System;
using System.Collections.Generic;
using System.Linq;

namespace DevLab.Plugins;

internal static class PluginSearch
{
    // 先限定分组，再按空白拆词。每个词都必须在某个字段内命中，不能跨字段拼字。
    public static PluginEntry[] Filter(IEnumerable<PluginEntry> entries, string group, string query)
    {
        if (group != null) entries = entries.Where(e => e.Info.Group == group);
        var words = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        return entries.Select(e => (Entry: e, Score: Score(e.Info, words)))
            .Where(result => result.Score >= 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Entry.Info.Group).ThenBy(result => result.Entry.Info.Name)
            .Select(result => result.Entry).ToArray();
    }

    private static int Score(DevLabPluginAttribute info, string[] words)
    {
        int total = 0;
        foreach (var word in words)
        {
            // 名称精确、连续和按序命中优先于描述、ID 中的命中。
            if (info.Name.Equals(word, StringComparison.OrdinalIgnoreCase)) total += 6;
            else if (info.Name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) total += 5;
            else if (Matches(info.Name, word)) total += 4;
            else if (info.Id.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     info.Description.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) total += 3;
            else if (Matches(info.Id, word) || Matches(info.Description, word)) total++;
            else return -1;
        }
        return total;
    }

    private static bool Matches(string text, string word)
    {
        int index = 0;
        foreach (char ch in text)
            if (char.ToUpperInvariant(ch) == char.ToUpperInvariant(word[index]) && ++index == word.Length)
                return true;
        return false;
    }
}
