namespace AliArchive.Ask.Rag;

public static class RepoPaths
{
    public static string FindRoot()
    {
        var fromEnv = Environment.GetEnvironmentVariable("ALI_ARCHIVE_ROOT");
        if (!string.IsNullOrWhiteSpace(fromEnv) && IsRoot(fromEnv))
            return Path.GetFullPath(fromEnv);

        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var dir = new DirectoryInfo(start);
            while (dir is not null)
            {
                if (IsRoot(dir.FullName))
                    return dir.FullName;
                dir = dir.Parent;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not find the Ali Archive repo root (content/famous-fights.md). Set ALI_ARCHIVE_ROOT.");
    }

    public static bool IsRoot(string path) =>
        File.Exists(Path.Combine(path, "content", "famous-fights.md"))
        && File.Exists(Path.Combine(path, "ask-the-archive", "fixtures", "synthetic-posts.json"));
}
