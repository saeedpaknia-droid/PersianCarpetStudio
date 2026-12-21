namespace PersianCarpetStudio.Core;

public sealed class KnotGrid
{
    private readonly int[] _cells;

    public KnotGrid(int width, int height, int initialColorIndex = 0)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if (initialColorIndex < 0) throw new ArgumentOutOfRangeException(nameof(initialColorIndex));

        Width = width;
        Height = height;
        _cells = new int[checked(width * height)];
        if (initialColorIndex != 0) Array.Fill(_cells, initialColorIndex);
    }

    public int Width { get; }
    public int Height { get; }

    public int GetColorIndex(int x, int y)
    {
        ValidateCoordinates(x, y);
        return _cells[(y * Width) + x];
    }

    public void SetColorIndex(int x, int y, int colorIndex)
    {
        ValidateCoordinates(x, y);
        if (colorIndex < 0) throw new ArgumentOutOfRangeException(nameof(colorIndex));
        _cells[(y * Width) + x] = colorIndex;
    }

    public int[] ToArray() => (int[])_cells.Clone();

    private void ValidateCoordinates(int x, int y)
    {
        if ((uint)x >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y));
    }
}
