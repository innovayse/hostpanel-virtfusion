using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Domain;

/// <summary>
/// The rules for references, names, relation strings, settings and paging cursors.
/// </summary>
public sealed class VirtFusionValuesTests
{
    /// <summary>
    /// Only the canonical decimal form of an id greater than zero is a reference.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="valid">Whether it is a reference.</param>
    [Theory]
    [InlineData("69", true)]
    [InlineData("2147483647", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("069", false)]
    [InlineData(" 69", false)]
    [InlineData("69 ", false)]
    [InlineData("+69", false)]
    [InlineData("6.9", false)]
    [InlineData("2147483648", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void References_AcceptOnlyTheCanonicalForm(string? value, bool valid)
    {
        Assert.Equal(valid, VirtFusionReferences.TryParse(value, out var id));
        Assert.Equal(valid, id > 0);
    }

    /// <summary>
    /// A name is 3 to 60 characters without surrounding spaces or control characters.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="valid">Whether it is valid.</param>
    [Theory]
    [InlineData("web", true)]
    [InlineData("web-0142", true)]
    [InlineData("server 1", true)]
    [InlineData("ab", false)]
    [InlineData(" web", false)]
    [InlineData("web ", false)]
    [InlineData("we\tb", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Names_FollowVirtFusionsLengthRule(string? name, bool valid)
    {
        Assert.Equal(valid, VirtFusionNames.IsValid(name));
    }

    /// <summary>
    /// A name of 60 characters is valid and one of 61 is not.
    /// </summary>
    [Fact]
    public void Names_HaveAMaximumOfSixtyCharacters()
    {
        Assert.True(VirtFusionNames.IsValid(new string('a', 60)));
        Assert.False(VirtFusionNames.IsValid(new string('a', 61)));
    }

    /// <summary>
    /// A relation string is the prefix and a safe client reference; anything that could change the path is refused.
    /// </summary>
    /// <param name="reference">The client reference.</param>
    /// <param name="relation">The expected relation string, or <see langword="null"/>.</param>
    [Theory]
    [InlineData("client-1", "hostpanel-client-1")]
    [InlineData("42", "hostpanel-42")]
    [InlineData("a_b", "hostpanel-a_b")]
    [InlineData("..", null)]
    [InlineData("a/b", null)]
    [InlineData("a b", null)]
    [InlineData("é", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Relations_AreSafePathSegments(string? reference, string? relation)
    {
        Assert.Equal(relation, VirtFusionRelations.For(reference));
    }

    /// <summary>
    /// The plugin finds its own relation string among those of a user and ignores another integration's.
    /// </summary>
    [Fact]
    public void Relations_FindOwn_IgnoresOtherStrings()
    {
        Assert.Equal("hostpanel-7", VirtFusionRelations.FindOwn(["acct-1", "hostpanel-7"]));
        Assert.Null(VirtFusionRelations.FindOwn(["acct-1", "hostpanel-"]));
        Assert.Null(VirtFusionRelations.FindOwn([]));
    }

    /// <summary>
    /// The IPv4 setting is a whole number from 0 to 16, 1 when empty, and nothing else.
    /// </summary>
    /// <param name="value">The setting.</param>
    /// <param name="count">The expected count, or <see langword="null"/> for a value that cannot be read.</param>
    [Theory]
    [InlineData(null, 1)]
    [InlineData("", 1)]
    [InlineData("0", 0)]
    [InlineData("2", 2)]
    [InlineData(" 3 ", 3)]
    [InlineData("16", 16)]
    [InlineData("17", null)]
    [InlineData("-1", null)]
    [InlineData("two", null)]
    public void Ipv4Setting_IsReadStrictly(string? value, int? count)
    {
        Assert.Equal(count, VirtFusionSettingValues.Ipv4Addresses(value));
    }

    /// <summary>
    /// The group setting is empty or an id.
    /// </summary>
    /// <param name="value">The setting.</param>
    /// <param name="valid">Whether it can be read.</param>
    /// <param name="group">The expected group, 0 for none.</param>
    [Theory]
    [InlineData(null, true, 0)]
    [InlineData("", true, 0)]
    [InlineData("2", true, 2)]
    [InlineData("default", false, 0)]
    public void GroupSetting_IsEmptyOrAnId(string? value, bool valid, int group)
    {
        Assert.Equal(valid, VirtFusionSettingValues.TryReadGroup(value, out var read));
        Assert.Equal(group, read);
    }

    /// <summary>
    /// The cursor is the number of the next page, none after the last page, and only a page number is accepted.
    /// </summary>
    [Fact]
    public void Paging_CursorIsTheNextPageNumber()
    {
        Assert.Equal("2", VirtFusionPaging.NextCursor(new VirtFusionPage<int>([1], 1, 2, 2)));
        Assert.Null(VirtFusionPaging.NextCursor(new VirtFusionPage<int>([1], 2, 2, 2)));
        Assert.True(VirtFusionPaging.TryReadCursor(null, out var first));
        Assert.Equal(VirtFusionPaging.FirstPage, first);
        Assert.False(VirtFusionPaging.TryReadCursor("next", out _));
    }

    /// <summary>
    /// The new user and the generated password never print their secrets.
    /// </summary>
    [Fact]
    public void SecretValues_PrintMasked()
    {
        Assert.DoesNotContain("owner@example.test", new VirtFusionNewUser("Sample", "owner@example.test", "hostpanel-1").ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", new VirtFusionGeneratedPassword("s3cret").ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("token=", new VirtFusionConsoleLink(new Uri("https://panel.example.test/t?token=x"), null).ToString(), StringComparison.Ordinal);
    }
}
