using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Demo.Server;

public enum DemoRenderMode
{
    Server,
    WebAssembly,
    Auto
}

/// <summary>
/// Configuration section "Demo". Override by environment variables Demo__RenderMode and Demo__Prerender.
/// </summary>
public class DemoOptions
{
    public const string SectionName = "Demo";

    public DemoRenderMode RenderMode { get; set; } = DemoRenderMode.WebAssembly;
    public bool Prerender { get; set; } = true;

    public IComponentRenderMode ToRenderMode()
    {
        return RenderMode switch
        {
            DemoRenderMode.Server => new InteractiveServerRenderMode(Prerender),
            DemoRenderMode.WebAssembly => new InteractiveWebAssemblyRenderMode(Prerender),
            DemoRenderMode.Auto => new InteractiveAutoRenderMode(Prerender),
            _ => throw new InvalidOperationException($"Unknown render mode '{RenderMode}'.")
        };
    }
}
