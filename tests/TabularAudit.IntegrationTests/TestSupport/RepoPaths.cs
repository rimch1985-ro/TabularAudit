namespace TabularAudit.IntegrationTests.TestSupport;

/// <summary>
/// Resolves repo-relative fixture paths (e.g. <c>samples/</c>) from the test output directory,
/// which is several levels below the repo root at run time.
/// </summary>
public static class RepoPaths
{
    public static string Root { get; } = FindRepoRoot();

    public static string Samples => Path.Combine(Root, "samples");

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TabularAudit.sln")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException("Could not locate repository root (TabularAudit.sln) from test output directory.");
        }

        return directory.FullName;
    }
}
