namespace Markwardt.CombatSim;

/// <summary>A sign as lines and filled areas, in a square from minus one to one with the Y axis pointing down.</summary>
/// <param name="Strokes">The lines, each as the points it runs through.</param>
/// <param name="Fills">The filled areas, each as the corners of a simple polygon.</param>
internal sealed record GlyphShape(Vector2[][] Strokes, Vector2[][] Fills);
