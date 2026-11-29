//додаткове 13

using System.Reflection;
using Core.Domain;

public class ArchitectureGuardTests
{
    [Fact]
    public void CoreAssembly_DoesNotReferenceEntityFramework()
    {
        Assembly coreAssembly = typeof(Product).Assembly;

        var efReferences = coreAssembly
            .GetReferencedAssemblies()
            .Where(a => a.Name is not null &&
                        a.Name.Contains("EntityFramework", StringComparison.OrdinalIgnoreCase))
            .Select(a => a.Name)
            .ToArray();

        Assert.Empty(efReferences);
    }
}