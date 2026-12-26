using CompanyScorecard.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CompanyScorecard.Infrastructure.Persistence;

public sealed class ScorecardDbContextFactory : IDesignTimeDbContextFactory<ScorecardDbContext>
{
    public ScorecardDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ScorecardDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=scorecard;Username=scorecard;Password=scorecard")
            .Options;
        return new ScorecardDbContext(options, new DesignTimeTenantContext());
    }

    private sealed class DesignTimeTenantContext : ITenantContext
    {
        public bool HasTenant => false;
        public Guid TenantId => Guid.Empty;
        public Guid UserId => Guid.Empty;
        public string Role => string.Empty;
    }
}
