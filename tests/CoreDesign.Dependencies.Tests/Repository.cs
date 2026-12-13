using System.Text.Json;
using System.Xml.Linq;

namespace CoreDesign.Dependencies.Tests;

/// <summary>A dependency declared in a project file, written as <c>kind:Name</c>.</summary>
/// <remarks>
/// Kinds: <c>package</c> (NuGet package), <c>project</c> (another CoreDesign project, which becomes a
/// package dependency when packed), <c>framework</c> (shared framework such as ASP.NET Core), and
/// <c>analyzer</c> (a source generator built into the package, not a dependency users install).
/// </remarks>
public sealed record Dependency(string Kind, string Name, string? Version)
{
    public string Key => $"{Kind}:{Name}";
}

/// <summary>A project under <c>src</c>, with the dependencies its project file declares.</summary>
public sealed record SourceProject(string Name, string Path, IReadOnlyList<Dependency> Dependencies);

/// <summary>Locates the repository and reads its project files and the dependency allowlist.</summary>
public static class Repository
{
    public static readonly string Root = FindRoot();

    public static string AllowlistPath => System.IO.Path.Combine(Root, "dependencies.allowed.json");

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(dir.FullName, "CoreDesign.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException("CoreDesign.slnx not found above " + AppContext.BaseDirectory);
    }

    /// <summary>Every project under <c>src</c>, packable or not, so nothing escapes the allowlist.</summary>
    public static IReadOnlyList<SourceProject> SourceProjects() =>
        Directory.EnumerateFiles(System.IO.Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}"))
            .Select(Read)
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .ToList();

    /// <summary>Every project under <c>src</c> and <c>tests</c>, for version consistency checks.</summary>
    public static IReadOnlyList<SourceProject> AllProjects() =>
        new[] { "src", "tests" }
            .SelectMany(folder => Directory.EnumerateFiles(System.IO.Path.Combine(Root, folder), "*.csproj", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}"))
            .Select(Read)
            .ToList();

    private static SourceProject Read(string path)
    {
        var xml = XDocument.Load(path);
        var dependencies = new List<Dependency>();

        foreach (var item in xml.Descendants().Where(e => e.Name.LocalName is "PackageReference" or "ProjectReference" or "FrameworkReference"))
        {
            var include = (string?)item.Attribute("Include");
            if (string.IsNullOrWhiteSpace(include)) continue;

            switch (item.Name.LocalName)
            {
                case "PackageReference":
                    var version = (string?)item.Attribute("Version") ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "Version")?.Value;
                    dependencies.Add(new Dependency("package", include, version));
                    break;
                case "FrameworkReference":
                    dependencies.Add(new Dependency("framework", include, null));
                    break;
                case "ProjectReference":
                    var name = System.IO.Path.GetFileNameWithoutExtension(include.Replace('\\', System.IO.Path.DirectorySeparatorChar));
                    var isAnalyzer = string.Equals((string?)item.Attribute("OutputItemType"), "Analyzer", StringComparison.OrdinalIgnoreCase);
                    dependencies.Add(new Dependency(isAnalyzer ? "analyzer" : "project", name, null));
                    break;
            }
        }

        return new SourceProject(System.IO.Path.GetFileNameWithoutExtension(path), path, dependencies);
    }

    public static Allowlist ReadAllowlist()
    {
        using var stream = File.OpenRead(AllowlistPath);
        return JsonSerializer.Deserialize<Allowlist>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
        }) ?? throw new InvalidOperationException("dependencies.allowed.json is empty.");
    }
}

/// <summary>The contents of <c>dependencies.allowed.json</c>.</summary>
public sealed class Allowlist
{
    public Dictionary<string, AllowedProject> Projects { get; init; } = [];

    /// <summary>Package name prefix to required version prefix, with the reason.</summary>
    public Dictionary<string, VersionPolicy> VersionPolicies { get; init; } = [];
}

public sealed class AllowedProject
{
    /// <summary>
    /// Most NuGet packages a project referencing this package may restore, or <c>null</c> for projects
    /// that are not installed by apps (source generators, the seed tool).
    /// </summary>
    public int? MaxTransitivePackages { get; init; }

    /// <summary><c>kind:Name</c> to the reason the dependency is needed.</summary>
    public Dictionary<string, string> Dependencies { get; init; } = [];
}

public sealed class VersionPolicy
{
    public string Version { get; init; } = "";
    public string Reason { get; init; } = "";
}
