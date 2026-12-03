namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The answer of a build (<c>POST /servers/{serverId}/build</c>): the server, and the root password VirtFusion
/// generated for it, which this answer is the only place to read.
/// </summary>
/// <param name="Server">The server as the build answered it.</param>
/// <param name="Password">The generated root password, or <see langword="null"/> when the answer carries none.</param>
public sealed record VirtFusionBuiltServer(VirtFusionServer Server, VirtFusionGeneratedPassword? Password);
