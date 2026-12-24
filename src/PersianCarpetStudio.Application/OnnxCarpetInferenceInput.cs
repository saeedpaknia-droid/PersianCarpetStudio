using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>Prepared, lossless model inputs for one carpet reconstruction request.</summary>
public sealed class OnnxCarpetInferenceInput
{
    /// <summary>Maximum source knots copied into the ONNX int64 input buffer (64 MB).</summary>
    public const long MaximumSourceKnotCount = 8_000_000;

    private readonly long[] _paletteIndices;
    private readonly float[] _paletteRgba;
    private readonly long[] _targetSize;

    private OnnxCarpetInferenceInput(
        long[] paletteIndices,
        float[] paletteRgba,
        long[] targetSize,
        int sourceWidth,
        int sourceHeight,
        int paletteSize)
    {
        _paletteIndices = paletteIndices;
        _paletteRgba = paletteRgba;
        _targetSize = targetSize;
        SourceWidth = sourceWidth;
        SourceHeight = sourceHeight;
        PaletteSize = paletteSize;
    }

    public int SourceWidth { get; }
    public int SourceHeight { get; }
    public int PaletteSize { get; }
    public ReadOnlyMemory<long> PaletteIndices => _paletteIndices;
    public ReadOnlyMemory<float> PaletteRgba => _paletteRgba;
    public ReadOnlyMemory<long> TargetSize => _targetSize;

    /// <summary>Checks source tensor dimensions before any large input buffer is allocated.</summary>
    public static void ValidateSourceSize(int sourceWidth, int sourceHeight, int paletteSize)
    {
        if (sourceWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceWidth));
        if (sourceHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceHeight));
        if (paletteSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(paletteSize));

        var knotCount = (long)sourceWidth * sourceHeight;
        if (knotCount > MaximumSourceKnotCount)
            throw new InvalidOperationException(
                $"The ONNX source input is limited to {MaximumSourceKnotCount:N0} knots " +
                "to protect CPU memory. Use a smaller source map before AI reconstruction.");
    }

    /// <summary>
    /// Converts a validated document into model tensors. Knot indices remain exact integers;
    /// palette channels are normalized from their original 8-bit RGBA values.
    /// </summary>
    public static OnnxCarpetInferenceInput Create(
        CarpetDocument source,
        int targetWidth,
        int targetHeight,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        cancellationToken.ThrowIfCancellationRequested();
        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));
        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));

        var sourceWidth = source.Grid.Width;
        var sourceHeight = source.Grid.Height;
        var paletteSize = source.Palette.Count;
        ValidateSourceSize(sourceWidth, sourceHeight, paletteSize);

        var indices = new long[checked((int)((long)sourceWidth * sourceHeight))];
        for (var y = 0; y < sourceHeight; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rowOffset = y * sourceWidth;
            for (var x = 0; x < sourceWidth; x++)
                indices[rowOffset + x] = source.Grid.GetColorIndex(x, y);
        }

        var rgba = new float[checked(paletteSize * 4)];
        for (var index = 0; index < paletteSize; index++)
        {
            var color = source.Palette[index];
            var offset = index * 4;
            rgba[offset] = color.Red / 255f;
            rgba[offset + 1] = color.Green / 255f;
            rgba[offset + 2] = color.Blue / 255f;
            rgba[offset + 3] = color.Alpha / 255f;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new OnnxCarpetInferenceInput(
            indices, rgba, [targetHeight, targetWidth],
            sourceWidth, sourceHeight, paletteSize);
    }

    /// <summary>Creates fresh ONNX wrappers over private, immutable input buffers without duplicating them.</summary>
    public NamedOnnxValue[] ToNamedOnnxValues() =>
    [
        NamedOnnxValue.CreateFromTensor("palette_indices",
            new DenseTensor<long>(_paletteIndices, [1, SourceHeight, SourceWidth])),
        NamedOnnxValue.CreateFromTensor("palette_rgba",
            new DenseTensor<float>(_paletteRgba, [1, PaletteSize, 4])),
        NamedOnnxValue.CreateFromTensor("target_size",
            new DenseTensor<long>(_targetSize.ToArray(), [1, 2]))
    ];
}
