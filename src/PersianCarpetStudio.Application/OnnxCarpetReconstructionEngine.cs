using Microsoft.ML.OnnxRuntime;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>
/// Runs a compatible ONNX carpet reconstruction model on CPU. Model output logits are
/// converted to exact palette indices by argmax; no RGB interpolation or new colors are created.
/// </summary>
public sealed class OnnxCarpetReconstructionEngine
{
    /// <summary>
    /// Caps the raw float-logit tensor at 128 MiB. The managed conversion buffer temporarily
    /// duplicates logits, so this keeps peak inference memory bounded before ONNX allocates output.
    /// </summary>
    public const long MaximumLogitBufferBytes = 128L * 1024 * 1024;

    public KnotGrid Reconstruct(
        CarpetDocument source,
        string modelPath,
        int targetWidth,
        int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(modelPath))
            throw new ArgumentException("An ONNX model path is required.", nameof(modelPath));

        ValidateInferenceBudget(targetWidth, targetHeight, source.Palette.Count);
        var inferenceInput = OnnxCarpetInferenceInput.Create(source, targetWidth, targetHeight);
        using var session = new InferenceSession(modelPath);
        var metadata = OnnxRuntimeGraphValidator.ValidateMetadata(
            session.InputMetadata.ToDictionary(
                item => item.Key,
                item => new OnnxRuntimeTensorMetadata(item.Key, item.Value.ElementType, item.Value.Dimensions)),
            session.OutputMetadata.ToDictionary(
                item => item.Key,
                item => new OnnxRuntimeTensorMetadata(item.Key, item.Value.ElementType, item.Value.Dimensions)));

        if (!metadata.IsValid)
            throw new InvalidDataException(metadata.Error ?? "The ONNX graph is incompatible.");

        using var outputs = session.Run(inferenceInput.ToNamedOnnxValues(), ["palette_logits"]);
        var logits = outputs.Single(output => output.Name == "palette_logits").AsTensor<float>();
        if (logits.Dimensions.Length != 4 ||
            logits.Dimensions[0] != 1 ||
            logits.Dimensions[1] != targetHeight ||
            logits.Dimensions[2] != targetWidth ||
            logits.Dimensions[3] != source.Palette.Count)
        {
            throw new InvalidDataException(
                "The model output dimensions do not match the requested carpet size and source palette.");
        }

        // Consume the ONNX tensor directly. Copying it into a second flattened float[]
        // would temporarily double the largest allocation for high-resolution carpet maps.
        var result = new KnotGrid(targetWidth, targetHeight);
        for (var y = 0; y < targetHeight; y++)
        for (var x = 0; x < targetWidth; x++)
        {
            var bestIndex = 0;
            var bestScore = float.NegativeInfinity;
            for (var paletteIndex = 0; paletteIndex < source.Palette.Count; paletteIndex++)
            {
                var score = logits[0, y, x, paletteIndex];
                if (!float.IsFinite(score))
                    throw new InvalidDataException("The model produced a non-finite palette score.");
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = paletteIndex;
                }
            }

            result.SetColorIndex(x, y, bestIndex);
        }

        return result;
    }

    /// <summary>Rejects requests whose output tensor would exceed the configured memory budget.</summary>
    public static long ValidateInferenceBudget(int targetWidth, int targetHeight, int paletteSize)
    {
        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));
        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));
        if (paletteSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(paletteSize));

        long requiredBytes;
        try
        {
            requiredBytes = checked((long)targetWidth * targetHeight * paletteSize * sizeof(float));
        }
        catch (OverflowException)
        {
            throw new ArgumentOutOfRangeException(nameof(targetWidth),
                "The requested AI Resize dimensions exceed the supported tensor size.");
        }

        if (requiredBytes > MaximumLogitBufferBytes)
        {
            var requiredMiB = requiredBytes / (1024d * 1024d);
            var limitMiB = MaximumLogitBufferBytes / (1024d * 1024d);
            throw new ArgumentOutOfRangeException(nameof(targetWidth),
                $"This AI Resize request needs about {requiredMiB:N1} MiB for model logits, above the {limitMiB:N0} MiB safety limit. Reduce the target dimensions or use a model with a smaller palette.");
        }

        return requiredBytes;
    }

    /// <summary>
    /// Converts NHWP-order logits to a discrete knot grid. Equal scores select the lowest
    /// palette index deterministically. The output can only reference the supplied palette.
    /// </summary>
    public static KnotGrid ConvertLogitsToGrid(
        ReadOnlySpan<float> logits,
        int targetWidth,
        int targetHeight,
        int paletteSize)
    {
        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));
        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));
        if (paletteSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(paletteSize));

        var expectedLength = checked(checked(targetWidth * targetHeight) * paletteSize);
        if (logits.Length != expectedLength)
            throw new ArgumentException("Logit count does not match the requested grid and palette dimensions.", nameof(logits));

        var result = new KnotGrid(targetWidth, targetHeight);
        var offset = 0;
        for (var y = 0; y < targetHeight; y++)
        for (var x = 0; x < targetWidth; x++)
        {
            var bestIndex = 0;
            var bestScore = float.NegativeInfinity;
            for (var paletteIndex = 0; paletteIndex < paletteSize; paletteIndex++)
            {
                var score = logits[offset++];
                if (!float.IsFinite(score))
                    throw new InvalidDataException("The model produced a non-finite palette score.");
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = paletteIndex;
                }
            }

            result.SetColorIndex(x, y, bestIndex);
        }

        return result;
    }
}
