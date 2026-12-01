// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host.Routing;

/// <summary>
/// Names the bridge method a controller action answers, like a route on a web controller.
/// The name is the contract with the UI (ui/src/bridge.ts): changing it breaks the page.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class BridgeMethodAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
