namespace LaunchR.Core.Tests;

public class RocketColorsTests
{
    [Theory]
    [InlineData(null, "#C7D4EF")]
    [InlineData("", "#C7D4EF")]
    [InlineData("not-a-colour", "#C7D4EF")]
    [InlineData("#2aa79b", "#2AA79B")]
    [InlineData(" #E0685A ", "#E0685A")]
    public void Resolve_FallsBackToTheDesignedRocketColour(string? input, string expected)
    {
        Assert.Equal(expected, RocketColors.Resolve(input));
    }

    [Fact]
    public void DefaultHex_MatchesTheSuppliedSvgRocketFill()
    {
        Assert.Equal("#C7D4EF", RocketColors.DefaultHex);
    }
}

public class ThemeModesTests
{
    [Theory]
    [InlineData("light", "light")]
    [InlineData("DARK", "dark")]
    [InlineData("  dark  ", "dark")]
    [InlineData("system", "system")]
    [InlineData("neon", "system")]
    [InlineData("", "system")]
    [InlineData(null, "system")]
    public void Normalize_AcceptsOnlySystemLightAndDark(string? input, string expected)
    {
        Assert.Equal(expected, ThemeModes.Normalize(input));
    }

    [Fact]
    public void All_ListsTheThreeChoices()
    {
        Assert.Equal(new[] { "system", "light", "dark" }, ThemeModes.All);
    }
}

public class ConfigHelpersTests
{
    [Fact]
    public void UniqueCollectionName_AvoidsExistingNames()
    {
        var existing = new List<CollectionConfig>
        {
            new() { Id = "1", Name = "Internet" },
            new() { Id = "2", Name = "Internet 2" },
        };

        Assert.Equal("Art", ConfigHelpers.UniqueCollectionName(existing, "Art"));
        Assert.Equal("Internet 3", ConfigHelpers.UniqueCollectionName(existing, "Internet"));
        Assert.Equal("Internet", ConfigHelpers.UniqueCollectionName(existing, "Internet", ignoreId: "1"));
    }

    [Fact]
    public void AddFromTarget_AddsOnceAndRejectsDuplicates()
    {
        var collection = ConfigHelpers.CreateCollection("Internet");

        Assert.True(ConfigHelpers.AddFromTarget(collection, "https://www.example.com/", out var first));
        Assert.NotNull(first);
        Assert.Equal("example.com", first!.Name);
        Assert.False(ConfigHelpers.AddFromTarget(collection, "https://www.example.com", out var duplicate));
        Assert.Null(duplicate);
        Assert.Single(collection.Apps);

        Assert.True(ConfigHelpers.AddFromTarget(collection, @"C:\Apps\tool.exe", out var second, name: "My Tool"));
        Assert.Equal("My Tool", second!.Name);
        Assert.False(ConfigHelpers.AddFromTarget(collection, "   ", out _));
    }

    [Fact]
    public void Move_ReordersAndBoundsChecks()
    {
        var list = new List<string> { "a", "b", "c" };
        Assert.True(ConfigHelpers.Move(list, 2, -1));
        Assert.Equal(new[] { "a", "c", "b" }, list);
        Assert.True(ConfigHelpers.Move(list, 0, 1));
        Assert.Equal(new[] { "c", "a", "b" }, list);
        Assert.False(ConfigHelpers.Move(list, 0, -1));
        Assert.False(ConfigHelpers.Move(list, 2, 1));
        Assert.False(ConfigHelpers.Move(list, 9, 1));
        Assert.False(ConfigHelpers.Move(list, 1, 0));
    }
}

public class AccentPaletteTests
{
    [Theory]
    [InlineData("#2aa79b", "#2AA79B")]
    [InlineData(" #E0685A ", "#E0685A")]
    [InlineData("red", null)]
    [InlineData("#12345", null)]
    [InlineData("#GGGGGG", null)]
    [InlineData(null, null)]
    [InlineData("", null)]
    public void NormalizeColor_ValidatesHex(string? input, string? expected)
    {
        Assert.Equal(expected, AccentPalette.NormalizeColor(input));
    }

    [Fact]
    public void Palette_ResolvesOptionsAndCustomColours()
    {
        Assert.Equal("Default", AccentPalette.FindByHex(null).Name);
        Assert.Equal("Teal", AccentPalette.FindByHex("#2aa79b").Name);
        var custom = AccentPalette.FindByHex("#123456");
        Assert.Equal("Custom", custom.Name);
        Assert.Equal("#123456", custom.Hex);
        Assert.Equal(8, AccentPalette.All.Count);
        Assert.Equal(8, AccentPalette.All.Select(a => a.Hex).Distinct().Count());
    }
}
