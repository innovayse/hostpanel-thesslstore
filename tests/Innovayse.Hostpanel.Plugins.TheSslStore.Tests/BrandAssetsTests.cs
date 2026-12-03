using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests;

/// <summary>The TheSSLStore logo is the one the vendor serves, unaltered, wherever the repository shows it, and the listing images exist.</summary>
public sealed partial class BrandAssetsTests
{
    /// <summary>
    /// The SHA-256 of the logo's paths, each written as its fill, a bar, its path data and a line feed, in the order the
    /// vendor's file lists them. It pins the path data and the colors of the file the logo was taken from, so a redrawn
    /// or recolored logo fails.
    /// </summary>
    private const string OfficialLogoDigest = "2a4c3eb1ef02b1cfd637830b7a33adf5138710621bf4b4549f4901bd3c8d00f2";

    /// <summary>The design sources that show the logo.</summary>
    private static readonly string[] DesignSources =
    [
        "thesslstore-cover.svg",
        "thesslstore-1-hero.svg",
        "thesslstore-2-settings.svg",
        "thesslstore-3-validation.svg",
    ];

    /// <summary>Finds a class rule that sets a fill, such as <c>.st0{fill:#0174C3;}</c>, in the style of an SVG.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"\.([\w-]+)\s*\{[^}]*?\bfill:\s*(#[0-9a-fA-F]+)", RegexOptions.CultureInvariant)]
    private static partial Regex FillRule();

    /// <summary>Reads the logo paths of an SVG file: the fill of each path, from its attribute or from its class.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The fill and path data of each path, in order.</returns>
    private static List<(string Fill, string Data)> LogoPaths(string path)
    {
        // XDocument.Load refuses a DTD by default, so the file cannot pull in anything external.
        var document = XDocument.Load(path);
        var rules = FillRule().Matches(string.Concat(
                document.Descendants().Where(element => element.Name.LocalName == "style").Select(element => element.Value)))
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

        return document.Descendants()
            .Where(element => element.Name.LocalName == "path")
            .Select(element => (
                element.Attribute("fill")?.Value ?? rules[element.Attribute("class")!.Value],
                element.Attribute("d")?.Value ?? string.Empty))
            .ToList();
    }

    /// <summary>Hashes the logo paths the way <see cref="OfficialLogoDigest"/> was made.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The lower case hexadecimal digest.</returns>
    private static string Digest(IEnumerable<(string Fill, string Data)> paths)
    {
        var text = string.Concat(paths.Select(p => p.Fill + "|" + p.Data + "\n"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>The icon is the vendor's logo with only a role and a title added to its root.</summary>
    [Fact]
    public void Icon_TheFile_IsTheVendorLogoWithOnlyARoleAndATitleAdded()
    {
        var iconPath = RepositoryFiles.ProjectFilePath("assets", "icon.svg");
        var root = XDocument.Load(iconPath).Root ?? throw new InvalidOperationException("The icon has no root.");

        Assert.Equal("img", root.Attribute("role")?.Value);
        Assert.Equal("0 0 245 72.6", root.Attribute("viewBox")?.Value);
        Assert.Equal("TheSSLStore", root.Elements().First().Value);
        Assert.Equal("title", root.Elements().First().Name.LocalName);
        var paths = LogoPaths(iconPath);
        Assert.Equal(32, paths.Count);
        Assert.Equal(OfficialLogoDigest, Digest(paths));
    }

    /// <summary>Every design source carries the vendor's path data and colors unchanged.</summary>
    [Fact]
    public void DesignSources_TheLogo_IsTheVendorPathDataUnchanged()
    {
        foreach (var name in DesignSources)
        {
            var path = RepositoryFiles.FilePath("design", name);
            Assert.Equal(OfficialLogoDigest, Digest(LogoPaths(path)));
        }
    }

    /// <summary>Every design source has its rendered WebP in the screenshots folder, the folder that ships.</summary>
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

    /// <summary>The readme names where the logo came from.</summary>
    [Fact]
    public void Readme_TheBrandSection_NamesTheSourceOfTheLogo()
    {
        var readme = File.ReadAllText(RepositoryFiles.FilePath("README.md"));

        Assert.Contains(
            "https://www.thesslstore.com/content/images/sslstore-powered-by-digicert-logo.svg",
            readme,
            StringComparison.Ordinal);
    }
}
