namespace MemeGenerator.Client;

/// <summary>Receives completed canvas interactions without depending on browser interop.</summary>
internal interface IStudioCanvasEvents
{
    /// <summary>Applies the geometry from a completed pointer interaction.</summary>
    /// <param name="index">Zone index.</param>
    /// <param name="x">Normalized left position.</param>
    /// <param name="y">Normalized top position.</param>
    /// <param name="width">Normalized width.</param>
    /// <param name="height">Normalized height.</param>
    void SetZone(int index, double x, double y, double width, double height);
}
