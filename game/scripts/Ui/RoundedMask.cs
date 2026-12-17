using Godot;

namespace Gwota.Game.Ui;

/// <summary>
/// Rounds a control's corners with <c>res://shaders/rounded_rect.gdshader</c> (a per-control material tracking its size),
/// so square art follows the rounded card frame.
/// </summary>
public static class RoundedMask
{
    private const string ShaderPath = "res://shaders/rounded_rect.gdshader";
    private static Shader? _shader;

    /// <summary>Rounds every corner to <paramref name="radius"/> (nothing when 0).</summary>
    public static T Apply<T>(T control, float radius)
        where T : Control => Apply(control, radius, radius, radius, radius);

    /// <summary>Rounds only the two bottom corners (a strip along a card's bottom edge).</summary>
    public static T ApplyBottom<T>(T control, float radius)
        where T : Control => Apply(control, 0, 0, radius, radius);

    private static T Apply<T>(T control, float topLeft, float topRight, float bottomRight, float bottomLeft)
        where T : Control
    {
        ArgumentNullException.ThrowIfNull(control);
        if (Math.Max(Math.Max(topLeft, topRight), Math.Max(bottomRight, bottomLeft)) <= 0)
        {
            return control;
        }

        _shader ??= GD.Load<Shader>(ShaderPath);
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("radii_px", new Vector4(topLeft, topRight, bottomRight, bottomLeft));
        control.Material = material;
        control.Resized += () => material.SetShaderParameter("size_px", control.Size);
        return control;
    }

    /// <summary>Drops the cached shader so no engine reference outlives the scene tree.</summary>
    public static void ClearCache() => _shader = null;
}
