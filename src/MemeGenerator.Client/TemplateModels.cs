namespace MemeGenerator.Client;

/// <summary>Represents a client application text zone.</summary>
public sealed record ClientZoneModel(string Label, double X, double Y, double Width, double Height);
/// <summary>Represents template data inside frontend services.</summary>
public sealed record ClientTemplateModel(Guid Id, string Name, string ImageUrl, int Width, int Height, ClientZoneModel[] Zones);
/// <summary>Represents a client catalogue page.</summary>
public sealed record ClientPageModel(ClientTemplateModel[] Items, int Total);
/// <summary>Represents an image selected in the browser.</summary>
public sealed record UploadModel(byte[] Bytes, string Name, string PreviewUrl);
/// <summary>Describes a localized operation failure without dropping entered data.</summary>
public sealed class ClientOperationException : Exception
{
    public string Code { get; }
    public string? Reference { get; }
    /// <summary>Creates a structured client error.</summary>
    /// <param name="code">Localizable code.</param>
    /// <param name="reference">Optional server diagnostic reference.</param>
    public ClientOperationException(string code, string? reference = null) : base(code) { Code = code; Reference = reference; }
}
/// <summary>Exposes a mutable rectangle to the template editor.</summary>
public sealed class ZoneAdapter
{
    public string Label { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 0.9;
    public double Height { get; set; } = 0.25;
    public string Text { get; set; } = "";
}
/// <summary>Exposes a small template card to the catalogue view.</summary>
public sealed record TemplateAdapter(Guid Id, string Name, string ImageUrl, int ZoneCount);

/// <summary>Maps presentation representations at the frontend boundary.</summary>
public static class PresentationMapper
{
    /// <summary>Maps a catalogue model to a card.</summary>
    /// <param name="model">The internal model.</param>
    /// <returns>A presentation card.</returns>
    public static TemplateAdapter ToAdapterFromModel(ClientTemplateModel model) => new(model.Id, model.Name, model.ImageUrl, model.Zones.Length);
    /// <summary>Maps a zone model to editable state.</summary>
    /// <param name="model">The internal zone.</param>
    /// <returns>An editable zone.</returns>
    public static ZoneAdapter ToAdapterFromModel(ClientZoneModel model) => new() { Label = model.Label, X = model.X, Y = model.Y, Width = model.Width, Height = model.Height };
    /// <summary>Maps an editor zone to internal service data.</summary>
    /// <param name="adapter">The editable zone.</param>
    /// <returns>An internal zone.</returns>
    public static ClientZoneModel ToModelFromAdapter(ZoneAdapter adapter) => new(adapter.Label, adapter.X, adapter.Y, adapter.Width, adapter.Height);
}
