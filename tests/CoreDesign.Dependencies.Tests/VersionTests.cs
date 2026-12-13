namespace CoreDesign.Dependencies.Tests;

/// <summary>
/// One version of each third-party package across the repository, and no move past a pinned major version
/// without a deliberate change to <c>dependencies.allowed.json</c>.
/// </summary>
public class VersionTests
{
    [Fact]
    public void EachPackageHasOneVersionAcrossSrcAndTests()
    {
        var conflicts = Repository.AllProjects()
            .SelectMany(p => p.Dependencies
                .Where(d => d.Kind == "package" && d.Version is not null)
                .Select(d => (d.Name, Version: d.Version!, Project: p.Name)))
            .GroupBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Select(d => d.Version).Distinct().Count() > 1)
            .Select(g => $"{g.Key}: " + string.Join(", ", g.GroupBy(d => d.Version).Select(v => $"{v.Key} ({string.Join(", ", v.Select(d => d.Project))})")))
            .ToList();

        Assert.True(conflicts.Count == 0, "Packages referenced with different versions:\n" + string.Join("\n", conflicts));
    }

    [Fact]
    public void VersionPoliciesAreFollowed()
    {
        var policies = Repository.ReadAllowlist().VersionPolicies;

        var violations = Repository.AllProjects()
            .SelectMany(p => p.Dependencies
                .Where(d => d.Kind == "package" && d.Version is not null)
                .SelectMany(d => policies
                    .Where(policy => d.Name.StartsWith(policy.Key, StringComparison.OrdinalIgnoreCase)
                                     && !d.Version!.StartsWith(policy.Value.Version, StringComparison.Ordinal))
                    .Select(policy => $"{p.Name}: {d.Name} {d.Version} (must start with {policy.Value.Version}: {policy.Value.Reason})")))
            .ToList();

        Assert.True(violations.Count == 0,
            "Version policy in dependencies.allowed.json not followed. Change the policy deliberately, or keep the version:\n" +
            string.Join("\n", violations));
    }
}
