using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;

/// <summary>
/// One call to the API, described before it is sent.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Operation">The label of the call, one of <c>VirtFusionOperations</c>, used in log lines and exception messages.</param>
/// <param name="Path">The path below <c>/api/v1/</c>, caller values already escaped.</param>
/// <param name="Query">The query arguments in clear text.</param>
/// <param name="Body">The JSON text sent as the body, or <see langword="null"/> for none.</param>
internal sealed record VirtFusionCall(
    HttpMethod Method,
    string Operation,
    string Path,
    IReadOnlyList<KeyValuePair<string, string>> Query,
    string? Body)
{
    /// <summary>
    /// Describes a read.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <param name="query">The query arguments.</param>
    /// <returns>The call.</returns>
    public static VirtFusionCall Get(string operation, string path, IReadOnlyList<KeyValuePair<string, string>> query)
    {
        return new VirtFusionCall(HttpMethod.Get, operation, path, query, null);
    }

    /// <summary>
    /// Describes a call that starts something and sends no body.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <returns>The call.</returns>
    public static VirtFusionCall Post(string operation, string path)
    {
        return new VirtFusionCall(HttpMethod.Post, operation, path, [], null);
    }

    /// <summary>
    /// Describes a call that starts something and sends a body.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <param name="query">The query arguments.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static VirtFusionCall Post<TBody>(
        string operation,
        string path,
        IReadOnlyList<KeyValuePair<string, string>> query,
        TBody body)
        where TBody : class
    {
        return new VirtFusionCall(HttpMethod.Post, operation, path, query, Serialize(body));
    }

    /// <summary>
    /// Describes a call that replaces something and sends a body.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static VirtFusionCall Put<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new VirtFusionCall(HttpMethod.Put, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that deletes something.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <returns>The call.</returns>
    public static VirtFusionCall Delete(string operation, string path)
    {
        return new VirtFusionCall(HttpMethod.Delete, operation, path, [], null);
    }

    /// <summary>
    /// Describes the call without its body, which can hold a root password request, a user's email address or a key.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"VirtFusionCall {{ Method = {Method}, Operation = {Operation}, Body = {(Body is null ? "none" : "***")} }}";
    }

    /// <summary>
    /// Writes a body as the JSON text VirtFusion reads, by the type the caller names.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The JSON text.</returns>
    private static string Serialize<TBody>(TBody body)
        where TBody : class
    {
        return JsonSerializer.Serialize(body, VirtFusionJson.Options);
    }
}
