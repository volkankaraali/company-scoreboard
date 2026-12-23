using System.Reflection;
using NetArchTest.Rules;

namespace CompanyScorecard.Architecture.Tests;

public class DomainArchitectureTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Domain_DoesNotReferenceFrameworkPackages()
    {
        var domain = typeof(CompanyScorecard.Domain.Availability).Assembly;
        var referenced = domain.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToArray();

        Assert.DoesNotContain(referenced, name =>
            name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) ||
            name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
            name.StartsWith("Npgsql", StringComparison.Ordinal));

        var result = Types.InAssembly(domain)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }
}
