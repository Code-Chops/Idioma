using CodeChops.Idioma.Generators;
using CodeChops.Idioma.Internals;

namespace CodeChops.Idioma.Tests;

/// <summary>
/// Tests for <see cref="SetTier"/>: the names generated code registers sets by. Which tier wins is tested with
/// <c>GeneratedCode.RegisterSets</c>.
/// </summary>
public sealed class SetTierTests
{
    [Test]
    public void Metadata_ShouldMatchWhatGeneratorWrites()
    {
        // Arrange & Act
        var members = Enum.GetNames<SetTier>();

        // Assert: the generator writes each tier by the name of its member, so a rename or a new tier must update it in
        // the same commit.
        typeof(SetTier).FullName.ShouldBe(PackageNames.SetTier);
        members.ShouldBe([PackageNames.LibrarySetsTier, PackageNames.RewordingsTier, PackageNames.ApplicationRewordingsTier]);
    }
}
