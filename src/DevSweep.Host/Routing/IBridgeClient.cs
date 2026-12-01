// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host.Routing;

/// <summary>Pushes events to the page (progress, live load, alert status).</summary>
public interface IBridgeClient
{
    void PostEvent(string name, object data);
}
