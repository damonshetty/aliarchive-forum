namespace AliArchive.Ask.Forum;

/// <summary>Minimal robots.txt reader (RFC 9309 groups, Allow/Disallow, * and $).</summary>
public sealed class RobotsTxt
{
    private readonly List<(bool Allow, string Pattern)> _rules;

    private RobotsTxt(List<(bool, string)> rules) => _rules = rules;

    public static RobotsTxt AllowAll { get; } = new([]);

    public static RobotsTxt Parse(string? text, string userAgentToken)
    {
        var groups = new List<(List<string> Agents, List<(bool, string)> Rules)>();
        List<string>? agents = null; List<(bool, string)>? rules = null; var lastWasAgent = false;
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var line = raw.Split('#')[0].Trim();
            if (line.Length == 0) continue;
            var colon = line.IndexOf(':');
            if (colon < 0) continue;
            var key = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();
            if (key == "user-agent")
            {
                if (!lastWasAgent || agents is null)
                {
                    agents = []; rules = [];
                    groups.Add((agents, rules));
                }
                agents.Add(value.ToLowerInvariant());
                lastWasAgent = true;
            }
            else if ((key == "allow" || key == "disallow") && rules is not null)
            {
                lastWasAgent = false;
                if (value.Length > 0) rules.Add((key == "allow", value));
            }
            else lastWasAgent = false;
        }
        var token = userAgentToken.ToLowerInvariant();
        var specific = groups.Where(g => g.Agents.Any(a => a != "*" && token.Contains(a))).SelectMany(g => g.Rules).ToList();
        if (specific.Count > 0 || groups.Any(g => g.Agents.Any(a => a != "*" && token.Contains(a))))
            return new RobotsTxt(specific);
        return new RobotsTxt(groups.Where(g => g.Agents.Contains("*")).SelectMany(g => g.Rules).ToList());
    }

    public bool IsAllowed(string pathAndQuery)
    {
        (bool Allow, int Length)? best = null;
        foreach (var (allow, pattern) in _rules)
        {
            if (!Matches(pattern, pathAndQuery)) continue;
            if (best is null || pattern.Length > best.Value.Length || (pattern.Length == best.Value.Length && allow))
                best = (allow, pattern.Length);
        }
        return best?.Allow ?? true;
    }

    private static bool Matches(string pattern, string path)
    {
        var anchored = pattern.EndsWith('$');
        var body = anchored ? pattern[..^1] : pattern;
        var regex = "^" + System.Text.RegularExpressions.Regex.Escape(body).Replace("\\*", ".*") + (anchored ? "$" : "");
        return System.Text.RegularExpressions.Regex.IsMatch(path, regex, System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
    }
}
