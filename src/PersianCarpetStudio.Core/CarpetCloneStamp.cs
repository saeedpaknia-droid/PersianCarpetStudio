namespace PersianCarpetStudio.Core;

public sealed record CarpetCloneStampOptions(
    int SourceCenterX,
    int SourceCenterY,
    int TargetCenterX,
    int TargetCenterY,
    int Radius = 8);

public sealed record CarpetCloneStampResult(KnotGrid Grid, int ChangedKnotCount, int SkippedSourceKnotCount);

/// <summary>Copies an indexed circular brush from one map location to another.</summary>
public static class CarpetCloneStamp
{
    public static CarpetCloneStampResult Apply(
        KnotGrid source,
        CarpetCloneStampOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        ValidateCenter(source, options.SourceCenterX, options.SourceCenterY, nameof(options.SourceCenterX));
        ValidateCenter(source, options.TargetCenterX, options.TargetCenterY, nameof(options.TargetCenterX));
        if (options.Radius is < 1 or > 256)
            throw new ArgumentOutOfRangeException(nameof(options.Radius));

        var output = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            output.SetColorIndex(x, y, source.GetColorIndex(x, y));

        var changed = 0;
        var skipped = 0;
        var radiusSquared = (long)options.Radius * options.Radius;
        for (var dy = -options.Radius; dy <= options.Radius; dy++)
        for (var dx = -options.Radius; dx <= options.Radius; dx++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if ((long)dx * dx + (long)dy * dy > radiusSquared)
                continue;
            var targetX = options.TargetCenterX + dx;
            var targetY = options.TargetCenterY + dy;
            if ((uint)targetX >= (uint)source.Width || (uint)targetY >= (uint)source.Height)
                continue;
            var sourceX = options.SourceCenterX + dx;
            var sourceY = options.SourceCenterY + dy;
            if ((uint)sourceX >= (uint)source.Width || (uint)sourceY >= (uint)source.Height)
            {
                skipped++;
                continue;
            }

            var color = source.GetColorIndex(sourceX, sourceY);
            if (output.GetColorIndex(targetX, targetY) != color)
            {
                output.SetColorIndex(targetX, targetY, color);
                changed++;
            }
        }

        return new CarpetCloneStampResult(output, changed, skipped);
    }

    private static void ValidateCenter(KnotGrid source, int x, int y, string parameterName)
    {
        if ((uint)x >= (uint)source.Width)
            throw new ArgumentOutOfRangeException(parameterName);
        if ((uint)y >= (uint)source.Height)
            throw new ArgumentOutOfRangeException(parameterName);
    }
}
