using Microsoft.AspNetCore.Http;
using System.Threading;

namespace Pipaslot.Mediator.Http.Internal;

/// <summary>
/// Fallback <see cref="IHttpContextAccessor"/> registered by <c>AddMediatorServer</c> only when the application did not
/// register one (<c>services.AddHttpContextAccessor()</c>). ASP.NET Core's <c>HttpContextFactory</c> fills any registered
/// accessor at the start of a request and clears it at the end, so this behaves like the framework's own implementation:
/// the context lives in an <see cref="AsyncLocal{T}"/> holder that is cleared on request end, so a context captured by
/// an async flow outliving its request reads <c>null</c> instead of a recycled <see cref="HttpContext"/>.
/// </summary>
internal sealed class MediatorHttpContextAccessor : IHttpContextAccessor
{
    private static readonly AsyncLocal<HttpContextHolder> _httpContextCurrent = new();

    public HttpContext? HttpContext
    {
        get => _httpContextCurrent.Value?.Context;
        set
        {
            var holder = _httpContextCurrent.Value;
            if (holder != null)
            {
                // Clear the trapped context in every execution context that still references this holder
                holder.Context = null;
            }

            if (value != null)
            {
                _httpContextCurrent.Value = new HttpContextHolder { Context = value };
            }
        }
    }

    private sealed class HttpContextHolder
    {
        public HttpContext? Context;
    }
}
