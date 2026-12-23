namespace CompanyScorecard.Application.Identity;

public sealed class GetOrganization
{
    private readonly IIdentityStore _store;
    private readonly ITenantContext _tenant;

    public GetOrganization(IIdentityStore store, ITenantContext tenant)
    {
        _store = store;
        _tenant = tenant;
    }

    public async Task<IdentityResult<OrganizationView>> HandleAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        if (!_tenant.HasTenant)
        {
            return IdentityResult<OrganizationView>.Fail(IdentityOutcome.MissingTenant);
        }

        if (organizationId != _tenant.TenantId)
        {
            return IdentityResult<OrganizationView>.Fail(IdentityOutcome.NotFound);
        }

        var organization = await _store.FindOrganizationByIdAsync(organizationId, cancellationToken);
        if (organization is null)
        {
            return IdentityResult<OrganizationView>.Fail(IdentityOutcome.NotFound);
        }

        return IdentityResult<OrganizationView>.Ok(new OrganizationView(organization.Id, organization.Name));
    }
}
