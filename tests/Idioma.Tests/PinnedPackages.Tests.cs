using System.Xml.Linq;

namespace CodeChops.Idioma.Tests;

/// <summary>
/// The package versions the repository pins on purpose. A bulk package update in an IDE rewrites some of them, so a
/// snapshot holds them all.
/// </summary>
public sealed class PinnedPackagesTests
{
    [Test]
    public Task PinnedVersions_ShouldNotChange()
    {
        // Arrange: a pin is a VersionOverride or a version range, such as [32.0.0]. Rider's bulk update rewrites each
        // VersionOverride, also one that names a property, and leaves this snapshot alone. Put the pin back, or accept the
        // snapshot when the change is meant. Directory.Packages.props and Idioma.Generators.csproj say why each one is
        // pinned.
        var root = AttributeReader.GetSolutionDirectory();

        // Act
        var lines = GetMsBuildFiles(root)
            .Select(file => (Path: Path.GetRelativePath(root, file).Replace('\\', '/'), Pins: GetPins(file).ToArray()))
            .Where(file => file.Pins.Length > 0)
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .SelectMany(file => file.Pins.Prepend(file.Path));

        // Assert
        return Verify(String.Join('\n', lines));
    }

    /// <summary>
    /// The project, props and targets files of a directory and of its subdirectories, but not of build output or of a
    /// hidden directory, such as a worktree in .claude.
    /// </summary>
    private static IEnumerable<string> GetMsBuildFiles(string directory)
    {
        var files = Directory.EnumerateFiles(directory)
            .Where(file => Path.GetExtension(file) is ".csproj" or ".props" or ".targets")
            .Concat(Directory.EnumerateDirectories(directory)
                .Where(subdirectory => Path.GetFileName(subdirectory) is not ("bin" or "obj") && !Path.GetFileName(subdirectory).StartsWith('.'))
                .SelectMany(GetMsBuildFiles));

        return files;
    }

    private static IEnumerable<string> GetPins(string file)
    {
        var pins = XDocument.Load(file)
            .Descendants()
            .Where(item => item.Name.LocalName is "PackageVersion" or "PackageReference" or "GlobalPackageReference")
            .Select(item => (Package: (string?)item.Attribute("Include") ?? (string?)item.Attribute("Update"), Pin: GetPin(item)))
            .Where(item => item.Package is not null && item.Pin is not null)
            .Select(item => $"  {item.Package} {item.Pin}");

        return pins;
    }

    /// <summary>
    /// The version an item pins, or <see langword="null"/>. That's its VersionOverride, or else its version when it's a
    /// range, such as [32.0.0].
    /// </summary>
    private static string? GetPin(XElement item)
    {
        var version = GetMetadata(item, "Version");
        var pin = GetMetadata(item, "VersionOverride") ?? (version is ['[' or '(', ..] ? version : null);
        return pin;
    }

    /// <summary>
    /// The metadata of an item, which MSBuild reads from an attribute or from a child element.
    /// </summary>
    private static string? GetMetadata(XElement item, string name)
    {
        var metadata = (string?)item.Attribute(name) ?? (string?)item.Element(item.Name.Namespace + name);
        return metadata;
    }
}
