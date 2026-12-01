// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DevSweep.Host.Routing;

/// <summary>The params of one message from the page, with typed readers. A missing required value throws <see cref="ArgumentException"/>.</summary>
public sealed class BridgeRequest(JsonObject parameters)
{
    public bool Has(string name) => parameters[name] is not null;

    public string String(string name) =>
        parameters[name]?.GetValue<string>() ?? throw new ArgumentException(Messages.ParameterRequired(name));

    public string String(string name, string fallback) => parameters[name]?.GetValue<string>() ?? fallback;

    public bool Bool(string name) =>
        parameters[name]?.GetValue<bool>() ?? throw new ArgumentException(Messages.ParameterRequired(name));

    /// <summary>A string array; empty when absent.</summary>
    public string[] Strings(string name) =>
        parameters[name]?.AsArray().Select(n => n?.GetValue<string>()).OfType<string>().ToArray() ?? [];

    /// <summary>The "ids" array every clean-up method takes.</summary>
    public string[] Ids() =>
        parameters["ids"] is null ? throw new ArgumentException(Messages.ParameterRequired("ids")) : Strings("ids");

    /// <summary>A string that may be absent (null) or present, even empty. Used for passwords: absent keeps the stored one.</summary>
    public string? OptionalString(string name) => parameters[name] is JsonValue v ? v.GetValue<string>() : null;

    public T Object<T>(string name) where T : class =>
        parameters[name].Deserialize<T>(JsonDefaults.Options) ?? throw new ArgumentException(Messages.ParameterRequired(name));
}
