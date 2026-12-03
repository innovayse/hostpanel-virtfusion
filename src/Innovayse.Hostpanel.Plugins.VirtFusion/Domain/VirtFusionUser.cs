namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The parts of a VirtFusion user the plugin acts on. The name and the email address are not kept, so they can never
/// reach a log line.
/// </summary>
/// <param name="Id">The user id, greater than zero.</param>
/// <param name="RelationStrings">The relation strings the user is linked by, in VirtFusion's order; empty when it has none.</param>
public sealed record VirtFusionUser(int Id, IReadOnlyList<string> RelationStrings);
