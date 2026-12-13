using System.Diagnostics;
using System.Text.Json;

namespace CoreDesign.Dependencies.Tests;

/// <summary>
/// Counts the NuGet packages a project restores when it references each CoreDesign package, the way a
/// user's project would, and compares the count with <c>maxTransitivePackages</c>. This catches heavy
/// dependencies that arrive indirectly, which the direct allowlist cannot see.
/// </summary>
/// <remarks>
/// Each case restores a throwaway project in the temp folder (outside the repository, so the repository's
/// build settings do not apply). Packages come from the local NuGet cache after the first run.
/// </remarks>
public class TransitiveDependencyTests
{
    private static readonly TimeSpan RestoreTimeout = TimeSpan.FromMinutes(3);

    public static TheoryData<string> PackagesWithACeiling()
    {
        var data = new TheoryData<string>();
        foreach (var (name, project) in Repository.ReadAllowlist().Projects.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (project.MaxTransitivePackages is not null) data.Add(name);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(PackagesWithACeiling))]
    public void RestoresExactlyItsCeilingOfPackages(string packageName)
    {
        var ceiling = Repository.ReadAllowlist().Projects[packageName].MaxTransitivePackages!.Value;
        var project = Repository.SourceProjects().Single(p => p.Name == packageName);

        var packages = RestoreConsumerOf(project.Path);

        Assert.True(packages.Count <= ceiling,
            $"A project referencing {packageName} now restores {packages.Count} packages; the ceiling is {ceiling}. " +
            "Find the dependency that brought them in. If it is justified, raise maxTransitivePackages in " +
            $"dependencies.allowed.json in the same pull request.\nPackages: {string.Join(", ", packages)}");
        Assert.True(packages.Count == ceiling,
            $"A project referencing {packageName} now restores {packages.Count} packages, fewer than the ceiling of {ceiling}. " +
            $"Lower maxTransitivePackages to {packages.Count} in dependencies.allowed.json so it cannot grow back unnoticed.");
    }

    /// <summary>Restores a throwaway project that references <paramref name="projectPath"/> and lists the packages it gets.</summary>
    private static List<string> RestoreConsumerOf(string projectPath)
    {
        // Same target framework as the package, so the consumer matches a real app on this release line.
        var targetFramework = System.Xml.Linq.XDocument.Load(projectPath).Descendants()
            .First(e => e.Name.LocalName == "TargetFramework").Value;

        var folder = Path.Combine(Path.GetTempPath(), "coredesign-dependency-check", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "Consumer.csproj"), $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>{targetFramework}</TargetFramework>
                  </PropertyGroup>
                  <ItemGroup>
                    <ProjectReference Include="{projectPath}" />
                  </ItemGroup>
                </Project>
                """);

            // The repository's global.json selects the SDK; use the same one for the consumer.
            var globalJson = Path.Combine(Repository.Root, "global.json");
            if (File.Exists(globalJson)) File.Copy(globalJson, Path.Combine(folder, "global.json"));

            Run(folder, "dotnet", "restore");

            using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "obj", "project.assets.json")));
            return assets.RootElement.GetProperty("libraries").EnumerateObject()
                .Where(library => library.Value.GetProperty("type").GetString() == "package")
                .Select(library => library.Name.Split('/')[0])
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch (IOException) { /* best effort */ }
        }
    }

    private static void Run(string workingDirectory, string fileName, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException($"Could not start {fileName}.");

        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(RestoreTimeout))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{fileName} {arguments} did not finish within {RestoreTimeout}.");
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{fileName} {arguments} failed ({process.ExitCode}):\n{output.Result}\n{error.Result}");
    }
}
