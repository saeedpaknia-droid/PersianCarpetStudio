using Microsoft.ML.OnnxRuntime;

namespace PersianCarpetStudio.Application;

/// <summary>Describes one runtime tensor node without exposing ONNX Runtime objects to callers.</summary>
public sealed record OnnxRuntimeTensorMetadata(string Name, Type ElementType, IReadOnlyList<int> Dimensions);

/// <summary>Outcome of checking a loaded ONNX graph against the v1 carpet reconstruction contract.</summary>
public sealed record OnnxRuntimeGraphValidationResult(bool IsValid, string? Error);

/// <summary>
/// Inspects the actual ONNX graph metadata. This is intentionally separate from manifest/hash
/// validation: a matching manifest cannot make an incompatible graph safe to execute.
/// </summary>
public static class OnnxRuntimeGraphValidator
{
    private static readonly (string Name, Type Type, string[] Shape)[] Inputs =
    [
        ("palette_indices", typeof(long), ["1", "source_height", "source_width"]),
        ("palette_rgba", typeof(float), ["1", "palette_size", "4"]),
        ("target_size", typeof(long), ["1", "2"])
    ];

    private static readonly (string Name, Type Type, string[] Shape)[] Outputs =
    [
        ("palette_logits", typeof(float), ["1", "target_height", "target_width", "palette_size"])
    ];

    /// <summary>Loads the graph on CPU, checks its real inputs and outputs, and always disposes the session.</summary>
    public static OnnxRuntimeGraphValidationResult ValidateModel(string modelPath)
    {
        if (string.IsNullOrWhiteSpace(modelPath))
            return Invalid("An ONNX model path is required.");

        try
        {
            using var session = new InferenceSession(modelPath);
            var inputMetadata = session.InputMetadata.ToDictionary(
                item => item.Key,
                item => new OnnxRuntimeTensorMetadata(item.Key, item.Value.ElementType, item.Value.Dimensions));
            var outputMetadata = session.OutputMetadata.ToDictionary(
                item => item.Key,
                item => new OnnxRuntimeTensorMetadata(item.Key, item.Value.ElementType, item.Value.Dimensions));

            return ValidateMetadata(inputMetadata, outputMetadata);
        }
        catch (Exception exception) when (exception is OnnxRuntimeException or IOException or
                                           UnauthorizedAccessException or ArgumentException)
        {
            return Invalid($"Could not inspect ONNX graph: {exception.Message}");
        }
    }

    /// <summary>Validates extracted graph metadata; exposed separately to allow deterministic unit tests.</summary>
    public static OnnxRuntimeGraphValidationResult ValidateMetadata(
        IReadOnlyDictionary<string, OnnxRuntimeTensorMetadata> inputs,
        IReadOnlyDictionary<string, OnnxRuntimeTensorMetadata> outputs)
    {
        var inputError = ValidateNodes("inputs", inputs, Inputs);
        if (inputError is not null)
            return Invalid(inputError);

        var outputError = ValidateNodes("outputs", outputs, Outputs);
        return outputError is null
            ? new OnnxRuntimeGraphValidationResult(true, null)
            : Invalid(outputError);
    }

    private static string? ValidateNodes(
        string direction,
        IReadOnlyDictionary<string, OnnxRuntimeTensorMetadata> actual,
        (string Name, Type Type, string[] Shape)[] expected)
    {
        if (actual.Count != expected.Length)
            return $"ONNX graph {direction} must contain exactly {expected.Length} tensors.";

        foreach (var contract in expected)
        {
            if (!actual.TryGetValue(contract.Name, out var tensor))
                return $"ONNX graph {direction} is missing tensor '{contract.Name}'.";

            if (tensor.ElementType != contract.Type)
                return $"ONNX tensor '{contract.Name}' has element type {tensor.ElementType.Name}; expected {contract.Type.Name}.";

            if (tensor.Dimensions.Count != contract.Shape.Length)
                return $"ONNX tensor '{contract.Name}' has an invalid rank.";

            for (var index = 0; index < contract.Shape.Length; index++)
            {
                var expectedDimension = contract.Shape[index];
                var actualDimension = tensor.Dimensions[index];
                if (int.TryParse(expectedDimension, out var fixedDimension))
                {
                    if (actualDimension != fixedDimension)
                        return $"ONNX tensor '{contract.Name}' dimension {index} must be {fixedDimension}.";
                }
                else if (actualDimension == 0 || actualDimension < -1)
                {
                    return $"ONNX tensor '{contract.Name}' dimension {index} must be dynamic (-1) or a positive fixed size.";
                }
            }
        }

        return null;
    }

    private static OnnxRuntimeGraphValidationResult Invalid(string error) => new(false, error);
}
