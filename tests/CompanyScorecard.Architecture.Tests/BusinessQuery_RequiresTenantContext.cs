namespace CompanyScorecard.Architecture.Tests;

public class BusinessQuery_RequiresTenantContext
{
    [Fact]
    [Trait("Category", "Unit")]
    public void BusinessQuery_RequiresTenantContext_OnOrganizationReads()
    {
        var source = File.ReadAllText(FindStoreFile());
        Assert.Contains("EnsureTenantContextForBusinessQuery", source, StringComparison.Ordinal);
        Assert.Contains("FindOrganizationByIdAsync", source, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "FindOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken)\n    {\n        var record = await _db.Organizations.IgnoreQueryFilters()",
            source.Replace("\r\n", "\n"),
            StringComparison.Ordinal);
    }

    private static string FindStoreFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "src",
                "CompanyScorecard.Infrastructure",
                "Persistence",
                "EfIdentityStore.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("EfIdentityStore.cs was not found.");
    }
}
