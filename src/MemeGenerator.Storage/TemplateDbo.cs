using MemeGenerator.Core;

namespace MemeGenerator.Storage;

/// <summary>Represents a template row inside the database component.</summary>
internal sealed record TemplateDbo(Guid Id, string Name, string ObjectKey, int Width, int Height)
{
    /// <summary>Maps stored values and ordered zone rows to an internal model.</summary>
    /// <param name="zones">The ordered zone records.</param>
    /// <returns>The application model.</returns>
    public TemplateModel ToModelFromDbo(ZoneDbo[] zones)
    {
        return new(Id, Name, ObjectKey, Width, Height,
            zones.Select(z => new ZoneModel(z.Label, z.X, z.Y, z.Width, z.Height)).ToArray());
    }
}

/// <summary>Represents the independently ordered rectangle rows.</summary>
internal sealed record ZoneDbo(string Label, double X, double Y, double Width, double Height);
