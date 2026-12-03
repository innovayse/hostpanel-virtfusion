namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// An operating system template (<c>GET /media/templates</c>), which the plugin offers as an image. The image id the host
/// keeps is the template id in decimal.
/// </summary>
/// <param name="Id">The template id, greater than zero.</param>
/// <param name="Name">The display name: the template name, followed by its variant when it has one.</param>
public sealed record VirtFusionTemplate(int Id, string Name)
{
    /// <summary>
    /// Gets the image id the host keeps for the template.
    /// </summary>
    public string ImageId => VirtFusionReferences.Format(Id);
}
