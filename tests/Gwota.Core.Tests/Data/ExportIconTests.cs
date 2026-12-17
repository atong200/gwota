using System.Buffers.Binary;
using Gwota.Core.Tests.Support;

namespace Gwota.Core.Tests.Data;

/// <summary>Guards the Windows executable icon: the export preset must point at a real multi-size .ico.</summary>
public class ExportIconTests
{
    private static readonly string GameDir = Path.Combine(RepoPaths.Root, "game");

    [Theory]
    [InlineData("application/icon")]
    [InlineData("application/console_wrapper_icon")]
    public void Windows_preset_uses_the_shipped_ico(string setting)
    {
        File.ReadLines(Path.Combine(GameDir, "export_presets.cfg")).ShouldContain($"{setting}=\"res://icon.ico\"");
    }

    [Fact]
    public void Ico_has_every_explorer_size_up_to_256()
    {
        var ico = File.ReadAllBytes(Path.Combine(GameDir, "icon.ico"));

        BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2)).ShouldBe((ushort)1);
        var count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
        var sizes = Enumerable.Range(0, count).Select(i => ico[6 + 16 * i] is 0 ? 256 : ico[6 + 16 * i]).ToList();

        sizes.ShouldContain(16);
        sizes.ShouldContain(32);
        sizes.ShouldContain(48);
        sizes.ShouldContain(256);
    }
}
