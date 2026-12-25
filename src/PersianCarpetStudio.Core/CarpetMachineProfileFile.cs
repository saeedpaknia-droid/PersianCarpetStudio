using System.Text.Json;
using System.Text.Json.Serialization;

namespace PersianCarpetStudio.Core;

/// <summary>Versioned JSON interchange for controller-neutral machine geometry profiles.</summary>
public static class CarpetMachineProfileFile
{
    private sealed record FileModel(
        string Format,
        int Version,
        CarpetMachineProfile Profile);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static string Serialize(CarpetMachineProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        profile.Validate();
        return JsonSerializer.Serialize(
            new FileModel("PersianCarpetStudio.MachineProfile", 1, profile),
            JsonOptions);
    }

    public static CarpetMachineProfile Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (string.IsNullOrWhiteSpace(json))
            throw new FormatException("Machine profile file is empty.");

        FileModel? model;
        try
        {
            model = JsonSerializer.Deserialize<FileModel>(json, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new FormatException("Machine profile JSON is invalid or contains unsupported fields.", exception);
        }

        if (model is null ||
            !string.Equals(model.Format, "PersianCarpetStudio.MachineProfile", StringComparison.Ordinal) ||
            model.Version != 1 ||
            model.Profile is null)
            throw new FormatException("Machine profile format or version is unsupported.");

        model.Profile.Validate();
        return model.Profile;
    }
}
