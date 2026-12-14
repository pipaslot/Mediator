using Microsoft.AspNetCore.Http;
using Pipaslot.Mediator.Authorization;
using System.Security.Claims;

namespace Pipaslot.Mediator.Http;

/// <summary>
/// <see cref="IClaimPrincipalAccessor"/> returning <c>HttpContext.User</c> of the current HTTP request, or <c>null</c> outside of one.
/// </summary>
/// <remarks>
/// Registered as a singleton by <see cref="ServiceCollectionExtensions.AddMediatorServer(Microsoft.Extensions.DependencyInjection.IServiceCollection)"/>.
/// It has the same name as <see cref="Pipaslot.Mediator.Authorization.ClaimPrincipalAccessor"/> from the core library, which
/// <c>AddMediator</c> registers and which reads <see cref="ClaimsPrincipal.Current"/>; <c>AddMediatorServer</c> removes that
/// core registration and replaces it with this class. Reads the context from <c>IHttpContextAccessor</c>; <c>AddMediatorServer</c>
/// registers a fallback accessor when the application did not call <c>services.AddHttpContextAccessor()</c>.
/// </remarks>
/// <param name="httpContextAccessor">Accessor of the current HTTP context.</param>
public class ClaimPrincipalAccessor(IHttpContextAccessor httpContextAccessor) : IClaimPrincipalAccessor
{
    /// <inheritdoc/>
    public ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;
}