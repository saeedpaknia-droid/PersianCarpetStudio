using System.Collections;

namespace PersianCarpetStudio.Core;

/// <summary>
/// Compact set of palette indices used by a knot grid. For normal project palettes,
/// a bit per possible index is substantially smaller than a HashSet entry per used color.
/// Extremely large standalone indices fall back to a sparse set.
/// </summary>
internal sealed class PaletteIndexUsage
{
    private readonly BitArray? _bits;
    private readonly HashSet<int>? _sparse;

    public PaletteIndexUsage(int maximumIndex)
    {
        if (maximumIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(maximumIndex));

        if (maximumIndex < CarpetGridLimits.MaximumKnotCount)
            _bits = new BitArray(maximumIndex + 1);
        else
            _sparse = new HashSet<int>();
    }

    public void Add(int paletteIndex)
    {
        if (paletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));

        if (_bits is not null)
        {
            if (paletteIndex >= _bits.Length)
                throw new ArgumentOutOfRangeException(nameof(paletteIndex));
            _bits[paletteIndex] = true;
        }
        else
        {
            _sparse!.Add(paletteIndex);
        }
    }

    public bool Contains(int paletteIndex)
    {
        if (paletteIndex < 0) return false;
        return _bits is not null
            ? paletteIndex < _bits.Length && _bits[paletteIndex]
            : _sparse!.Contains(paletteIndex);
    }

    public int Count
    {
        get
        {
            if (_bits is null) return _sparse!.Count;
            var count = 0;
            foreach (bool isSet in _bits)
                if (isSet) count++;
            return count;
        }
    }

    public IEnumerable<int> Indices
    {
        get
        {
            if (_bits is not null)
            {
                for (var index = 0; index < _bits.Length; index++)
                    if (_bits[index])
                        yield return index;
                yield break;
            }

            foreach (var index in _sparse!.Order())
                yield return index;
        }
    }
}
