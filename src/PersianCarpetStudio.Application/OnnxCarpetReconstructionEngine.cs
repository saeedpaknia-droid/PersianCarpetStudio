using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>
/// Runs a compatible ONNX carpet reconstruction model on CPU. Model output logits are
/// converted to exact palette indices by argmax; no RGB interpolation or new colors are created.
/// </summary>
public sealed class OnnxCarpetReconstructionEngine
{
    public KnotGrid Reconstruct(
        CarpetDocument source,
        string modelPath,
        int targetWidth,
        int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(modelPath))
            throw new ArgumentException("An ONNX model path is required.", nameof(modelPath));
        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));
        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));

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

        var paletteSize = source.Palette.Count;
        var indexData = source.Grid.ToArray().Select(index => (long)index).ToArray();
        var paletteData = new float[checked(paletteSize * 4)];
        for (var index = 0; index < paletteSize; index++)
        {
            var color = source.Palette[index];
            var paletteOffset = index * 4;
            paletteData[paletteOffset] = color.Red / 255f;
            paletteData[paletteOffset + 1] = color.Green / 255f;
            paletteData[paletteOffset + 2] = color.Blue / 255f;
            paletteData[paletteOffset + 3] = color.Alpha / 255f;
        }

        var targetSize = new long[] { targetHeight, targetWidth };
        var inputs = new[]
        {
            NamedOnnxValue.CreateFromTensor("palette_indices",
                new DenseTensor<long>(indexData, [1, source.Grid.Height, source.Grid.Width])),
            NamedOnnxValue.CreateFromTensor("palette_rgba",
                new DenseTensor<float>(paletteData, [1, paletteSize, 4])),
            NamedOnnxValue.CreateFromTensor("target_size",
                new DenseTensor<long>(targetSize, [1, 2]))
        };

        using var outputs = session.Run(inputs, ["palette_logits"]);
        var logits = outputs.Single(output => output.Name == "palette_logits").AsTensor<float>();
        if (logits.Dimensions.Length != 4 ||
            logits.Dimensions[0] != 1 ||
            logits.Dimensions[1] != targetHeight ||
            logits.Dimensions[2] != targetWidth ||
            logits.Dimensions[3] != paletteSize)
        {
            throw new InvalidDataException(
                "The model output dimensions do not match the requested carpet size and source palette.");
        }

        var flattenedLogits = new float[checked(targetWidth * targetHeight * paletteSize)];
        var offset = 0;
        for (var y = 0; y < targetHeight; y++)
        for (var x = 0; x < targetWidth; x++)
        for (var paletteIndex = 0; paletteIndex < paletteSize; paletteIndex++)
            flattenedLogits[offset++] = logits[0, y, x, paletteIndex];

        return ConvertLogitsToGrid(flattenedLogits, targetWidth, targetHeight, paletteSize);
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
