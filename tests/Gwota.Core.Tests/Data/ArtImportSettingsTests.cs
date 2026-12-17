using Gwota.Core.Tests.Support;

namespace Gwota.Core.Tests.Data;

/// <summary>
/// Art is drawn far smaller than its source (768x1024 shown ~100-200 px tall): without mipmaps it looks grainy.
/// Guards the Godot settings that keep it smooth.
/// </summary>
public class ArtImportSettingsTests
{
    private static readonly string GameDir = Path.Combine(RepoPaths.Root, "game");

    public static TheoryData<string> TextureImports()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(GameDir, "assets"), "*.import", SearchOption.AllDirectories)
                     .Where(file => File.ReadLines(file).Contains("importer=\"texture\""))
                     .Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetRelativePath(GameDir, file).Replace('\\', '/'));
        }

        return data;
    }

    [Fact]
    public void Shipped_art_is_imported()
    {
        TextureImports().Count.ShouldBeGreaterThan(0);
    }

    [Theory]
    [MemberData(nameof(TextureImports))]
    public void Every_image_is_imported_with_mipmaps(string import)
    {
        File.ReadLines(Path.Combine(GameDir, import)).ShouldContain("mipmaps/generate=true");
    }

    [Fact]
    public void New_images_get_mipmaps_and_canvas_items_sample_them()
    {
        var project = File.ReadAllText(Path.Combine(GameDir, "project.godot"));

        project.ShouldContain("[importer_defaults]\n\ntexture={\n\"mipmaps/generate\": true\n}");
        project.ShouldContain("textures/canvas_textures/default_texture_filter=2");
    }
}
