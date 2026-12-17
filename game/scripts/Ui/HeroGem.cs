using Godot;

namespace Gwota.Game.Ui;

/// <summary>A small faceted gold diamond marking hero cards, drawn to fill its rect.</summary>
public sealed partial class HeroGem : Control
{
    public override void _Draw()
    {
        var center = Size / 2;
        var half = Size / 2;
        DrawColoredPolygon(Diamond(center, half), Palette.HeroShade);
        DrawColoredPolygon(Diamond(center, half * 0.78f), Palette.Hero);
        DrawColoredPolygon(Diamond(center, half * 0.38f), Palette.HeroName);
    }

    private static Vector2[] Diamond(Vector2 center, Vector2 half) =>
    [
        center + new Vector2(0, -half.Y),
        center + new Vector2(half.X, 0),
        center + new Vector2(0, half.Y),
        center + new Vector2(-half.X, 0),
    ];
}
