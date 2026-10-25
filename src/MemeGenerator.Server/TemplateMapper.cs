using MemeGenerator.Contracts;
using MemeGenerator.Core;

namespace MemeGenerator.Server;

/// <summary>Maps transport definitions at the API boundary.</summary>
internal static class TemplateMapper
{
    /// <summary>Converts an incoming transport definition.</summary>
    /// <param name="dto">The bound request.</param>
    /// <returns>An internal definition for validation.</returns>
    public static TemplateInputModel ToModelFromDto(TemplateInputDto dto)
    {
        return new(dto.Name,
            dto.Zones?.Select(z => z is null ? null! : new ZoneModel(z.Label, z.X, z.Y, z.Width, z.Height)).ToArray()!);
    }

    /// <summary>Converts a persisted model to a public contract.</summary>
    /// <param name="model">Internal template.</param>
    /// <returns>Public metadata without storage credentials.</returns>
    public static TemplateDto ToDtoFromModel(TemplateModel model)
    {
        return new(model.Id, model.Name,
            $"/images/{model.ObjectKey}", model.Width, model.Height,
            model.Zones.Select(z => new ZoneDto(z.Label, z.X, z.Y, z.Width, z.Height)).ToArray());
    }
}
