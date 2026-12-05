namespace MemeGenerator.Core;

/// <summary>Defines a text area independent of transport and storage.</summary>
/// <param name="Label">The user-visible label.</param>
/// <param name="X">Normalized horizontal position.</param>
/// <param name="Y">Normalized vertical position.</param>
/// <param name="Width">Normalized width.</param>
/// <param name="Height">Normalized height.</param>
public sealed record ZoneModel(string Label, double X, double Y, double Width, double Height);

/// <summary>Represents a saved template.</summary>
/// <param name="Id">The stable identifier.</param>
/// <param name="Name">The name.</param>
/// <param name="ObjectKey">The immutable image object key.</param>
/// <param name="Width">Image width in pixels.</param>
/// <param name="Height">Image height in pixels.</param>
/// <param name="Zones">Ordered zones.</param>
public sealed record TemplateModel(Guid Id, string Name, string ObjectKey, int Width, int Height, ZoneModel[] Zones);

/// <summary>Represents a requested template definition.</summary>
/// <param name="Name">The requested name.</param>
/// <param name="Zones">The requested ordered zones.</param>
public sealed record TemplateInputModel(string Name, ZoneModel[] Zones);

/// <summary>Contains a safely decoded and normalized image.</summary>
/// <param name="Bytes">Encoded PNG bytes.</param>
/// <param name="Width">The pixel width.</param>
/// <param name="Height">The pixel height.</param>
public sealed record ImageModel(byte[] Bytes, int Width, int Height);

/// <summary>Contains a page of matching templates.</summary>
/// <param name="Items">The requested items.</param>
/// <param name="Total">The total matching count.</param>
public sealed record TemplatePageModel(TemplateModel[] Items, int Total);

/// <summary>Represents an expected functional success or failure.</summary>
/// <typeparam name="T">The successful result type.</typeparam>
/// <param name="Value">The confirmed result, when successful.</param>
/// <param name="Error">A stable error code, when unsuccessful.</param>
public sealed record Outcome<T>(T? Value, string? Error) where T : class;
