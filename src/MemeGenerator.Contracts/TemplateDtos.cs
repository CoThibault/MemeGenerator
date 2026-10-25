namespace MemeGenerator.Contracts;

/// <summary>Transfers a text zone in normalized image coordinates.</summary>
/// <param name="Label">The editor label.</param>
/// <param name="X">The left edge from zero to one.</param>
/// <param name="Y">The top edge from zero to one.</param>
/// <param name="Width">The relative width.</param>
/// <param name="Height">The relative height.</param>
public sealed record ZoneDto(string Label, double X, double Y, double Width, double Height);

/// <summary>Transfers template metadata and ordered zones.</summary>
/// <param name="Id">The template identifier.</param>
/// <param name="Name">The display name.</param>
/// <param name="ImageUrl">The same-origin public image path.</param>
/// <param name="Width">The image width in pixels.</param>
/// <param name="Height">The image height in pixels.</param>
/// <param name="Zones">The ordered text zones.</param>
public sealed record TemplateDto(Guid Id, string Name, string ImageUrl, int Width, int Height, ZoneDto[] Zones);

/// <summary>Transfers a bounded page of templates.</summary>
/// <param name="Items">The templates in this page.</param>
/// <param name="Total">The number of matching templates.</param>
public sealed record TemplatePageDto(TemplateDto[] Items, int Total);

/// <summary>Transfers the editable template definition.</summary>
/// <param name="Name">The template name.</param>
/// <param name="Zones">The ordered zones.</param>
public sealed record TemplateInputDto(string Name, ZoneDto[] Zones);
