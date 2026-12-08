using System.Reflection;

namespace Implock.Generator.Tests;

public class RoslynFloorTests
{
    // Roslyn shipped with the SDK floor in global.json (10.0.100 -> 5.0.0). An analyzer that
    // references a newer compiler is rejected with CS9057 by hosts running an older one.
    private static readonly Version Floor = new(5, 0, 0, 0);

    [Fact]
    public void Generator_references_no_compiler_newer_than_the_sdk_floor()
    {
        var generator = typeof(ImplockGenerator).Assembly;

        var newer = generator.GetReferencedAssemblies()
            .Where(r => r.Name is not null && r.Name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
            .Where(r => r.Version > Floor)
            .Select(r => $"{r.Name} {r.Version}")
            .ToList();

        Assert.Empty(newer);
    }
}
