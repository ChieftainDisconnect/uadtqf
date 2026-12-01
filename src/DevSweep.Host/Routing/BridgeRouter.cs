// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;

namespace DevSweep.Host.Routing;

/// <summary>
/// Finds the controller action for a bridge method and runs it. Controllers are made once per bridge
/// (one per window), from the service provider plus the window's shell and event client.
/// </summary>
public sealed class BridgeRouter
{
    private static readonly IReadOnlyDictionary<string, (Type Controller, MethodInfo Action)> Routes = Discover();
    private readonly Dictionary<Type, object> _controllers;

    public BridgeRouter(IServiceProvider services, IHostShell shell, IBridgeClient client)
    {
        _controllers = Routes.Values.Select(r => r.Controller).Distinct()
            .ToDictionary(t => t, t => Create(t, services, shell, client));
    }

    /// <summary>Fills the controller's constructor: the shell and the event client by type, everything else from the services.</summary>
    private static object Create(Type type, IServiceProvider services, IHostShell shell, IBridgeClient client)
    {
        var ctor = type.GetConstructors().Single();
        var args = ctor.GetParameters().Select(p =>
            p.ParameterType == typeof(IHostShell) ? shell
            : p.ParameterType == typeof(IBridgeClient) ? client
            : services.GetRequiredService(p.ParameterType)).ToArray();
        return ctor.Invoke(args);
    }

    /// <summary>Every bridge method name, for tests.</summary>
    public static IEnumerable<string> Methods => Routes.Keys;

    public async Task<IResult> InvokeAsync(string method, JsonObject parameters)
    {
        if (!Routes.TryGetValue(method, out var route)) throw new ArgumentException(Messages.UnknownMethod(method));
        var args = route.Action.GetParameters().Length == 0 ? [] : new object[] { new BridgeRequest(parameters) };
        object? value;
        try { value = route.Action.Invoke(_controllers[route.Controller], args); }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
        if (value is Task task)
        {
            await task;
            value = task.GetType().GetProperty("Result")?.GetValue(task);
        }
        return value as IResult
            ?? throw new InvalidOperationException($"{route.Controller.Name}.{route.Action.Name} bir IResult döndürmeli.");
    }

    /// <summary>The data a successful result carries; true when it carries none.</summary>
    public static object? DataOf(IResult result) =>
        result.GetType().GetProperty(nameof(IDataResult<object>.Data)) is { } data ? data.GetValue(result) : true;

    private static Dictionary<string, (Type, MethodInfo)> Discover()
    {
        var routes = new Dictionary<string, (Type, MethodInfo)>(StringComparer.Ordinal);
        foreach (var type in typeof(BridgeRouter).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(BridgeControllerBase).IsAssignableFrom(t)))
            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                if (m.GetCustomAttribute<BridgeMethodAttribute>() is { } attr)
                    routes.Add(attr.Name, (type, m));
        return routes;
    }
}
