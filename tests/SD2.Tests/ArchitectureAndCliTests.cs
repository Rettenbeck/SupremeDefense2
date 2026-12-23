// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Xml.Linq;
using SD2.Core.Numerics;

namespace SD2.Tests;

public sealed class ArchitectureAndCliTests
{
    [Fact]
    public void CoreHasOnlyFrameworkDependenciesAndIsolatedProject()
    {
        string[] dependencies = typeof(Fixed6).Assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!).ToArray();
        Assert.All(dependencies, name =>
        {
            Assert.True(name.StartsWith("System.", StringComparison.Ordinal) || name is "System" or "netstandard" or "mscorlib", name);
            Assert.False(name.StartsWith("System.Net", StringComparison.Ordinal), name);
        });
        var root = FindRoot();
        var core = XDocument.Load(Path.Combine(root, "src/SD2.Core/SD2.Core.csproj"));
        Assert.Empty(core.Descendants("PackageReference"));
        Assert.Empty(core.Descendants("ProjectReference"));
        var headless = XDocument.Load(Path.Combine(root, "src/SD2.Headless/SD2.Headless.csproj"));
        Assert.Equal(new[] { "../SD2.Core/SD2.Core.csproj", "../SD2.Persistence/SD2.Persistence.csproj", "../SD2.Presentation/SD2.Presentation.csproj", "../SD2.Rules/SD2.Rules.csproj", "../SD2.Session/SD2.Session.csproj", "../SD2.Simulation/SD2.Simulation.csproj" },
            headless.Descendants("ProjectReference").Select(r => r.Attribute("Include")!.Value).Order().ToArray());
        var simulation = XDocument.Load(Path.Combine(root, "src/SD2.Simulation/SD2.Simulation.csproj"));
        Assert.Equal(new[] { "../SD2.Core/SD2.Core.csproj", "../SD2.Rules/SD2.Rules.csproj" },
            simulation.Descendants("ProjectReference").Select(r => r.Attribute("Include")!.Value).Order().ToArray());
        var rules = XDocument.Load(Path.Combine(root, "src/SD2.Rules/SD2.Rules.csproj"));
        Assert.Empty(rules.Descendants("PackageReference"));
        Assert.Equal("../SD2.Core/SD2.Core.csproj", Assert.Single(rules.Descendants("ProjectReference")).Attribute("Include")?.Value);
        Assert.DoesNotContain(typeof(SD2.Rules.RulesPackage).Assembly.GetReferencedAssemblies(),
            r => r.Name!.StartsWith("Arch", StringComparison.Ordinal) || r.Name!.StartsWith("Godot", StringComparison.Ordinal) ||
                 r.Name!.StartsWith("SD2.Simulation", StringComparison.Ordinal));
        var session = XDocument.Load(Path.Combine(root, "src/SD2.Session/SD2.Session.csproj"));
        Assert.Empty(session.Descendants("PackageReference"));
        Assert.Equal(new[] { "../SD2.Core/SD2.Core.csproj", "../SD2.Rules/SD2.Rules.csproj", "../SD2.Simulation/SD2.Simulation.csproj" },
            session.Descendants("ProjectReference").Select(r => r.Attribute("Include")!.Value).Order().ToArray());
        Assert.DoesNotContain(typeof(SD2.Session.LocalSession).Assembly.GetReferencedAssemblies(),
            r => r.Name!.StartsWith("Arch", StringComparison.Ordinal) || r.Name!.StartsWith("Godot", StringComparison.Ordinal) ||
                 r.Name!.StartsWith("System.Net", StringComparison.Ordinal));
        Assert.DoesNotContain(typeof(SD2.Simulation.SimulationMatch).Assembly.GetReferencedAssemblies(),
            r => r.Name == "SD2.Session");
        var persistence = XDocument.Load(Path.Combine(root, "src/SD2.Persistence/SD2.Persistence.csproj"));
        Assert.Empty(persistence.Descendants("PackageReference"));
        Assert.Equal(new[] { "../SD2.Core/SD2.Core.csproj", "../SD2.Rules/SD2.Rules.csproj", "../SD2.Simulation/SD2.Simulation.csproj" },
            persistence.Descendants("ProjectReference").Select(r => r.Attribute("Include")!.Value).Order().ToArray());
        Assert.DoesNotContain(typeof(SD2.Persistence.SnapshotCodec).Assembly.GetReferencedAssemblies(), r => r.Name is "Arch" or "SD2.Session" || r.Name!.StartsWith("Godot", StringComparison.Ordinal));
        var archPackage = Assert.Single(simulation.Descendants("PackageReference"));
        Assert.Equal("Arch", archPackage.Attribute("Include")?.Value);
        Assert.Equal("[3.2.0]", archPackage.Attribute("Version")?.Value);
        Assert.DoesNotContain(typeof(SD2.Simulation.SimulationWorld).Assembly.GetReferencedAssemblies(),
            r => r.Name!.StartsWith("Godot", StringComparison.Ordinal) || r.Name!.StartsWith("System.Net", StringComparison.Ordinal));
        var api = typeof(SD2.Simulation.SimulationWorld).Assembly.GetExportedTypes();
        Assert.All(api, type =>
        {
            Assert.DoesNotContain(type.GetFields(), f => f.FieldType.Namespace?.StartsWith("Arch", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(type.GetMethods(), m => m.ReturnType.IsByRef ||
                m.ReturnType.Namespace?.StartsWith("Arch", StringComparison.Ordinal) == true ||
                m.GetParameters().Any(p => p.ParameterType.Namespace?.StartsWith("Arch", StringComparison.Ordinal) == true));
        });
        Assert.Empty(headless.Descendants("PackageReference"));
        var presentation = XDocument.Load(Path.Combine(root, "src/SD2.Presentation/SD2.Presentation.csproj"));
        Assert.Empty(presentation.Descendants("PackageReference"));
        Assert.Equal("../SD2.Session/SD2.Session.csproj", Assert.Single(presentation.Descendants("ProjectReference")).Attribute("Include")?.Value);
        Assert.DoesNotContain(typeof(SD2.Presentation.VisualFrame).Assembly.GetReferencedAssemblies(),
            r => r.Name!.StartsWith("Godot", StringComparison.Ordinal) || r.Name!.StartsWith("Arch", StringComparison.Ordinal));
        var client = XDocument.Load(Path.Combine(root, "src/SD2.Client/SD2.Client.csproj"));
        Assert.Equal("../SD2.Presentation/SD2.Presentation.csproj", Assert.Single(client.Descendants("ProjectReference")).Attribute("Include")?.Value);
        Assert.All(new[] { typeof(SD2.Simulation.SimulationMatch).Assembly, typeof(SD2.Session.LocalSession).Assembly, typeof(SD2.Persistence.SnapshotCodec).Assembly },
            assembly => Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name is "SD2.Presentation" or "SD2.Client"));
        var solution = File.ReadAllText(Path.Combine(root, "SupremeDefense2.sln"));
        Assert.DoesNotContain("experiments", solution, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Godot", solution, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DemoProducesRepeatableGoldenOutputUnderDifferentCultures()
    {
        var first = Invoke("--demo");
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(first, Invoke("--demo"));
        }
        finally { CultureInfo.CurrentCulture = old; }
        Assert.Equal(0, first.Exit);
        Assert.Empty(first.Error);
        Assert.Contains("ticks=30", first.Output);
        Assert.Contains("energy_100_per_second=100", first.Output);
        Assert.Contains("fractional_1.000001_per_second=1.000001", first.Output);
        Assert.Contains("negative_rate=-1.000001", first.Output);
        Assert.Contains("grid_cells=16777216", first.Output);
        Assert.Contains("pcg_vector=a15c02b7 7b47f409 ba1d3330 83d2f293 bfa4784b cbed606e", first.Output);
        Assert.Contains("pcg_restore=ok", first.Output);
        Assert.EndsWith("SD2_FOUNDATION_PASS" + Environment.NewLine, first.Output);
        Assert.Equal(first, Invoke());
    }

    [Fact]
    public void AlternateSeedIsRepeatableAndChangesVector()
    {
        var a = Invoke("--demo", "--seed", "99");
        Assert.Equal(a, Invoke("--demo", "--seed", "99"));
        Assert.Equal(0, a.Exit);
        Assert.NotEqual(Invoke("--demo").Output, a.Output);
        Assert.Contains("pcg_seed=99", a.Output);
    }

    [Fact]
    public void VersionHelpAndInvalidInputHaveExplicitExitStatus()
    {
        var help = Invoke("--help");
        Assert.Equal(0, help.Exit);
        Assert.Contains("Usage:", help.Output);
        var version = Invoke("--version");
        Assert.Equal(0, version.Exit);
        Assert.Equal(File.ReadAllText(Path.Combine(FindRoot(), "VERSION")).Trim(), version.Output.Trim());
        foreach (string[] args in new string[][] { ["foo"], ["--demo", "--seed", "-1"], ["--demo", "--seed", "18446744073709551616"], ["--demo", "--seed", "1 "] })
        {
            var failure = Invoke(args);
            Assert.Equal(2, failure.Exit);
            Assert.NotEmpty(failure.Error);
            Assert.DoesNotContain("SD2_FOUNDATION_PASS", failure.Output);
        }
    }

    private static (int Exit, string Output, string Error) Invoke(params string[] args)
    {
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        using var error = new StringWriter(CultureInfo.InvariantCulture);
        int exit = Headless.Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "SupremeDefense2.sln")))
                return dir.FullName;
        throw new InvalidOperationException("Run the tests from a repository build.");
    }
}
