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

        Assert.DoesNotContain(referenced, name => !IsAllowedDomainReference(name));

        var result = Types.InAssembly(domain)
            .ShouldNot()
            .HaveDependencyOnAny(
                "CompanyScorecard.Application",
                "CompanyScorecard.Infrastructure",
                "CompanyScorecard.Api",
                "Microsoft.AspNetCore",
                "Microsoft.EntityFrameworkCore",
                "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful);

        var csproj = File.ReadAllText(FindDomainProjectFile());
        Assert.DoesNotContain("<PackageReference", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("<ProjectReference", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("<FrameworkReference", csproj, StringComparison.Ordinal);
    }

    private static bool IsAllowedDomainReference(string name) =>
        name.StartsWith("System", StringComparison.Ordinal) ||
        name is "mscorlib" or "netstandard" or "Microsoft.CSharp";

    private static string FindDomainProjectFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "src",
                "CompanyScorecard.Domain",
                "CompanyScorecard.Domain.csproj");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Domain project file was not found.");
    }
}
