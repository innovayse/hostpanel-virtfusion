using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests;

/// <summary>
/// The VirtFusion logo is the official one, unaltered, wherever the repository shows it, and the listing images exist.
/// </summary>
public sealed class BrandAssetsTests
{
    /// <summary>
    /// The SHA-256 of the logo's paths, each written as its fill, a bar, its path data and a line feed, in the order the
    /// official file lists them. It pins the path data and the colors of the file the logo was taken from, so a redrawn
    /// or recolored logo fails.
    /// </summary>
    private const string OfficialLogoDigest = "489dcace2e81ca8a21897a4764106143e4f07d6800ab86f5c67755df659f280f";

    /// <summary>
    /// The SHA-256 of the official app icon, so a replaced or edited icon fails.
    /// </summary>
    private const string OfficialIconDigest = "294d405426f22f2904a15aef181e771fe3b885df045006cdeefcb9d80548f52e";

    /// <summary>
    /// The design sources that show the logo.
    /// </summary>
    private static readonly string[] DesignSources =
    [
        "virtfusion-cover.svg",
        "virtfusion-1-hero.svg",
        "virtfusion-2-settings.svg",
        "virtfusion-3-servers.svg",
    ];

    /// <summary>
    /// Reads the logo paths of an SVG file: the fill and path data of each path, in order.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The fill and path data of each path.</returns>
    private static List<(string Fill, string Data)> LogoPaths(string path)
    {
        // XDocument.Load refuses a DTD by default, so the file cannot pull in anything external.
        var document = XDocument.Load(path);
        return document.Descendants()
            .Where(element => element.Name.LocalName == "path")
            .Select(element => (
                element.Attribute("fill")?.Value ?? string.Empty,
                element.Attribute("d")?.Value ?? string.Empty))
            .ToList();
    }

    /// <summary>
    /// Hashes the logo paths the way <see cref="OfficialLogoDigest"/> was made.
    /// </summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The lower case hexadecimal digest.</returns>
    private static string Digest(IEnumerable<(string Fill, string Data)> paths)
    {
        var text = string.Concat(paths.Select(p => p.Fill + "|" + p.Data + "\n"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>
    /// The icon is the official app icon, byte for byte.
    /// </summary>
    [Fact]
    public void Icon_TheFile_IsTheOfficialAppIconUnaltered()
    {
        var bytes = File.ReadAllBytes(RepositoryFiles.ProjectFilePath("assets", "icon.png"));

        Assert.Equal(OfficialIconDigest, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
    }

    /// <summary>
    /// Every design source carries the official path data and colors unchanged.
    /// </summary>
    [Fact]
    public void DesignSources_TheLogo_IsTheOfficialPathDataUnchanged()
    {
        foreach (var name in DesignSources)
        {
            var path = RepositoryFiles.FilePath("design", name);
            Assert.Equal(OfficialLogoDigest, Digest(LogoPaths(path)));
        }
    }

    /// <summary>
    /// Every design source has its rendered WebP in the screenshots folder, the folder that ships.
    /// </summary>
    [Fact]
    public void Screenshots_EveryDesignSource_HasItsWebpImage()
    {
        foreach (var name in DesignSources)
        {
            var image = RepositoryFiles.FilePath("screenshots", Path.GetFileNameWithoutExtension(name) + ".webp");
            Assert.True(File.Exists(image), image + " is missing");
            Assert.Equal("RIFF", Encoding.ASCII.GetString(File.ReadAllBytes(image), 0, 4));
        }
    }

    /// <summary>
    /// The readme names where the logo and the icon came from.
    /// </summary>
    [Fact]
    public void Readme_TheBrandSection_NamesTheSourcesOfTheLogoAndTheIcon()
    {
        var readme = File.ReadAllText(RepositoryFiles.FilePath("README.md"));

        Assert.Contains("https://virtfusion.com/build/assets/logo-DRSpXP06.svg", readme, StringComparison.Ordinal);
        Assert.Contains("https://virtfusion.com/images/apple-touch-icon.png", readme, StringComparison.Ordinal);
    }
}
