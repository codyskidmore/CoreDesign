namespace CoreDesign.Dependencies.Tests;

/// <summary>
/// Each project under <c>src</c> declares exactly the dependencies listed for it in
/// <c>dependencies.allowed.json</c>: nothing added without review, nothing removed without updating the list.
/// </summary>
public class DirectDependencyTests
{
    private static readonly Allowlist Allowed = Repository.ReadAllowlist();

    public static TheoryData<string> Projects()
    {
        var data = new TheoryData<string>();
        foreach (var project in Repository.SourceProjects()) data.Add(project.Name);
        return data;
    }

    [Fact]
    public void EveryProjectIsInTheAllowlist_AndEveryEntryIsAProject()
    {
        var projects = Repository.SourceProjects().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);

        var unlisted = projects.Except(Allowed.Projects.Keys).Order().ToList();
        var stale = Allowed.Projects.Keys.Except(projects).Order().ToList();

        Assert.True(unlisted.Count == 0,
            $"Add these projects to dependencies.allowed.json, with a reason for each dependency: {string.Join(", ", unlisted)}");
        Assert.True(stale.Count == 0,
            $"Remove these entries from dependencies.allowed.json; no such project exists under src: {string.Join(", ", stale)}");
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void DeclaresExactlyTheAllowedDependencies(string projectName)
    {
        var project = Repository.SourceProjects().Single(p => p.Name == projectName);
        Assert.True(Allowed.Projects.TryGetValue(projectName, out var allowed), $"{projectName} is not in dependencies.allowed.json.");

        var declared = project.Dependencies.Select(d => d.Key).ToHashSet(StringComparer.Ordinal);
        var unexpected = declared.Except(allowed.Dependencies.Keys).Order().ToList();
        var missing = allowed.Dependencies.Keys.Except(declared).Order().ToList();

        Assert.True(unexpected.Count == 0,
            $"{projectName} declares dependencies that are not in dependencies.allowed.json: {string.Join(", ", unexpected)}. " +
            "Every user of a package must need each of its dependencies (CoreDesign-Dependency-Proposal.md, rule 1). " +
            "If this one is justified, add it to the allowlist with the reason, in the same pull request.");
        Assert.True(missing.Count == 0,
            $"{projectName} no longer declares {string.Join(", ", missing)}. Remove them from dependencies.allowed.json.");
    }

    [Fact]
    public void EveryAllowedDependencyHasAReason()
    {
        var blank = Allowed.Projects
            .SelectMany(p => p.Value.Dependencies.Where(d => string.IsNullOrWhiteSpace(d.Value)).Select(d => $"{p.Key} {d.Key}"))
            .ToList();

        Assert.True(blank.Count == 0, $"Give each dependency a reason in dependencies.allowed.json: {string.Join(", ", blank)}");
    }
}
