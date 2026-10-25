namespace MemeGenerator.Core;

/// <summary>Validates user-supplied template definitions at chain entry.</summary>
public interface ITemplateValidator
{
    /// <summary>Checks names and finite, bounded normalized rectangles.</summary>
    /// <param name="input">The untrusted input.</param>
    /// <returns>A stable error code, or null when valid.</returns>
    string? Validate(TemplateInputModel input);
}

/// <inheritdoc />
public sealed class TemplateValidator : ITemplateValidator
{
    /// <inheritdoc />
    public string? Validate(TemplateInputModel input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 120)
            return "invalid_name";
        if (input.Zones is null || input.Zones.Length is < 1 or > 12)
            return "invalid_zones";
        foreach (var zone in input.Zones)
        {
            if (zone is null || string.IsNullOrWhiteSpace(zone.Label) || zone.Label.Length > 60)
                return "invalid_zones";
            if (!double.IsFinite(zone.X) || !double.IsFinite(zone.Y) ||
                !double.IsFinite(zone.Width) || !double.IsFinite(zone.Height) ||
                zone.X < 0 || zone.Y < 0 || zone.Width < 0.02 || zone.Height < 0.02 ||
                zone.X + zone.Width > 1.000001 || zone.Y + zone.Height > 1.000001)
                return "invalid_zones";
        }
        return null;
    }
}
