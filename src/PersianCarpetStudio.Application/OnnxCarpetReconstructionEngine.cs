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
    /// <summary>Conservative CPU inference limits for the current full-frame ONNX graph.</summary>
    public const long MaximumOutputKnotCount = 2_000_000;
    public const long MaximumOutputLogitCount = 40_000_000;
    /// <summary>Maximum raw float logits buffer (128 MiB) for CPU inference.</summary>
    public const long MaximumOutputLogitBufferBytes = 128L * 1024 * 1024;

    public static void ValidateOutputSize(int targetWidth, int targetHeight, int paletteSize)
    {
        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));
        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));
        if (paletteSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(paletteSize));

        var knotCount = (long)targetWidth * targetHeight;
        if (knotCount > MaximumOutputKnotCount)
            throw new InvalidOperationException(
                $"CPU AI reconstruction is limited to {MaximumOutputKnotCount:N0} output knots per run. " +
                "Use a smaller target size; tiled inference is not enabled in this model version.");

        if (knotCount > MaximumOutputLogitCount / paletteSize)
            throw new InvalidOperationException(
                $"The requested output exceeds the {MaximumOutputLogitCount:N0}-logit CPU safety limit. " +
                "Reduce the target dimensions or palette size.");

        var maximumLogitsByMemory = MaximumOutputLogitBufferBytes / sizeof(float);
        if (knotCount > maximumLogitsByMemory / paletteSize)
            throw new InvalidOperationException(
                $"The requested output exceeds the {MaximumOutputLogitBufferBytes / (1024 * 1024):N0} MiB " +
                "CPU logits-buffer limit. Reduce the target dimensions or palette size.");
    }

    public KnotGrid Reconstruct(
        CarpetDocument source,
        string modelPath,
        int targetWidth,
        int targetHeight,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(modelPath))
            throw new ArgumentException("An ONNX model path is required.", nameof(modelPath));

        ValidateOutputSize(targetWidth, targetHeight, source.Palette.Count);
        var inferenceInput = OnnxCarpetInferenceInput.Create(source, targetWidth, targetHeight, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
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

        using var runOptions = new RunOptions();
        using var cancellationRegistration = cancellationToken.Register(
            static state => ((RunOptions)state!).Terminate = true,
            runOptions);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var outputs = session.Run(
                inferenceInput.ToNamedOnnxValues(), ["palette_logits"], runOptions);
            cancellationToken.ThrowIfCancellationRequested();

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

            return ConvertTensorToGrid(
                logits, targetWidth, targetHeight, source.Palette.Count, cancellationToken);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(
                "ONNX carpet reconstruction was cancelled.", cancellationToken);
        }
    }

    private static KnotGrid ConvertTensorToGrid(
        Tensor<float> logits,
        int targetWidth,
        int targetHeight,
        int paletteSize,
        CancellationToken cancellationToken)
    {
        var result = new KnotGrid(targetWidth, targetHeight);
        for (var y = 0; y < targetHeight; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var x = 0; x < targetWidth; x++)
            {
                var bestIndex = 0;
                var bestScore = float.NegativeInfinity;
                for (var paletteIndex = 0; paletteIndex < paletteSize; paletteIndex++)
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
        }

        return result;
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

        // Keep this public conversion helper under the same allocation and CPU limits as
        // the ONNX inference path, before allocating a grid or scanning caller-owned logits.
        ValidateOutputSize(targetWidth, targetHeight, paletteSize);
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
