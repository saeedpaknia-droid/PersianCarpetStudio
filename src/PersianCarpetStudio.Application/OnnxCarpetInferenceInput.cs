using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>Prepared, lossless model inputs for one carpet reconstruction request.</summary>
public sealed class OnnxCarpetInferenceInput
{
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

    /// <summary>
    /// Converts a validated document into model tensors. Knot indices remain exact integers;
    /// palette channels are normalized from their original 8-bit RGBA values.
    /// </summary>
    public static OnnxCarpetInferenceInput Create(
        CarpetDocument source,
        int targetWidth,
        int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));
        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));

        var indices = source.Grid.ToArray().Select(index => (long)index).ToArray();
        var paletteSize = source.Palette.Count;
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

        return new OnnxCarpetInferenceInput(
            indices, rgba, [targetHeight, targetWidth],
            source.Grid.Width, source.Grid.Height, paletteSize);
    }

    /// <summary>Creates fresh ONNX values so each inference call owns its input buffers.</summary>
    public NamedOnnxValue[] ToNamedOnnxValues() =>
    [
        NamedOnnxValue.CreateFromTensor("palette_indices",
            new DenseTensor<long>(_paletteIndices.ToArray(), [1, SourceHeight, SourceWidth])),
        NamedOnnxValue.CreateFromTensor("palette_rgba",
            new DenseTensor<float>(_paletteRgba.ToArray(), [1, PaletteSize, 4])),
        NamedOnnxValue.CreateFromTensor("target_size",
            new DenseTensor<long>(_targetSize.ToArray(), [1, 2]))
    ];
}
