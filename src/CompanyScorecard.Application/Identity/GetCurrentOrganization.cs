namespace CompanyScorecard.Application.Identity;

public sealed class GetCurrentOrganization
{
    private readonly IIdentityStore _store;
    private readonly ITenantContext _tenant;

    public GetCurrentOrganization(IIdentityStore store, ITenantContext tenant)
    {
        _store = store;
        _tenant = tenant;
    }

    public async Task<IdentityResult<OrganizationView>> HandleAsync(CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant)
        {
            return IdentityResult<OrganizationView>.Fail(IdentityOutcome.MissingTenant);
        }

        var organization = await _store.FindOrganizationByIdAsync(_tenant.TenantId, cancellationToken);
        if (organization is null)
        {
            return IdentityResult<OrganizationView>.Fail(IdentityOutcome.NotFound);
        }

        return IdentityResult<OrganizationView>.Ok(new OrganizationView(organization.Id, organization.Name));
    }
}
