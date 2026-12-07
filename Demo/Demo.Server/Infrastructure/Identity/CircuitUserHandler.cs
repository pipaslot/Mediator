using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// Keeps <see cref="CircuitUser"/> in sync with the authentication state of the circuit.
/// </summary>
public sealed class CircuitUserHandler(AuthenticationStateProvider authenticationStateProvider, CircuitUser circuitUser)
    : CircuitHandler, IDisposable
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        authenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        await Apply(authenticationStateProvider.GetAuthenticationStateAsync());
    }

    public void Dispose()
    {
        authenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> state)
    {
        _ = Apply(state);
    }

    private async Task Apply(Task<AuthenticationState> state)
    {
        circuitUser.Principal = (await state).User;
    }
}
