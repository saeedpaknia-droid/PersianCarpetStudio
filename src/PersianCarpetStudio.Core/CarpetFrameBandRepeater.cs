namespace PersianCarpetStudio.Core;

/// <summary>
/// Applies a user-approved, detector-supported repeat plan to the four straight
/// sides of detected frame rings. Corners and unselected sides retain the base resize.
/// </summary>
public static class CarpetFrameBandRepeater
{
    private const double MinimumRepeatConfidence = 0.72;

    public static KnotGrid Apply(
        KnotGrid source,
        KnotGrid resizedBase,
        IReadOnlyList<CarpetFrameBandSuggestion> bands,
        IReadOnlyList<CarpetFrameSideResizeRecommendation> selections)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(resizedBase);
        ArgumentNullException.ThrowIfNull(bands);
        ArgumentNullException.ThrowIfNull(selections);
        if (resizedBase.Width <= 0 || resizedBase.Height <= 0)
            throw new ArgumentException("The resized grid must have positive dimensions.", nameof(resizedBase));

        var result = new KnotGrid(resizedBase.Width, resizedBase.Height);
        for (var y = 0; y < resizedBase.Height; y++)
        for (var x = 0; x < resizedBase.Width; x++)
            result.SetColorIndex(x, y, resizedBase.GetColorIndex(x, y));

        var unsafeLayers = FindUnsafeTargetLayers(source, resizedBase, bands);
        foreach (var band in bands)
        {
            if (unsafeLayers.Contains(band.LayerIndex) || band.Inset < 0 || band.Thickness <= 0 ||
                band.Inset + band.Thickness >= source.Width - band.Inset ||
                band.Inset + band.Thickness >= source.Height - band.Inset)
                continue;

            var sourceX0 = band.Inset;
            var sourceX1 = source.Width - band.Inset;
            var sourceY0 = band.Inset;
            var sourceY1 = source.Height - band.Inset;
            var targetX0 = ScaleBoundary(sourceX0, resizedBase.Width, source.Width);
            var targetX1 = ScaleBoundary(sourceX1, resizedBase.Width, source.Width);
            var targetY0 = ScaleBoundary(sourceY0, resizedBase.Height, source.Height);
            var targetY1 = ScaleBoundary(sourceY1, resizedBase.Height, source.Height);
            var targetThicknessX = Math.Max(1,
                ScaleBoundary(band.Inset + band.Thickness, resizedBase.Width, source.Width) - targetX0);
            var targetThicknessY = Math.Max(1,
                ScaleBoundary(band.Inset + band.Thickness, resizedBase.Height, source.Height) - targetY0);

            foreach (var selection in selections.Where(item =>
                         item.LayerIndex == band.LayerIndex &&
                         item.Mode == CarpetFrameSideResizeMode.RepeatPattern))
            {
                if (band.RepeatPeriodKnots < 2 ||
                    band.RepeatConfidence < MinimumRepeatConfidence ||
                    band.RepeatSideCount < 2 ||
                    (band.RepeatSides & selection.Side) != selection.Side)
                    continue;

                switch (selection.Side)
                {
                    case CarpetFrameBandRepeatSides.Top:
                        RepeatHorizontal(source, result, band, sourceX0 + band.Thickness,
                            sourceX1 - band.Thickness, targetX0 + targetThicknessX,
                            targetX1 - targetThicknessX, targetY0, targetY0 + targetThicknessY,
                            band.RepeatPeriodKnots, true);
                        break;
                    case CarpetFrameBandRepeatSides.Bottom:
                        RepeatHorizontal(source, result, band, sourceX0 + band.Thickness,
                            sourceX1 - band.Thickness, targetX0 + targetThicknessX,
                            targetX1 - targetThicknessX, targetY1 - targetThicknessY, targetY1,
                            band.RepeatPeriodKnots, false);
                        break;
                    case CarpetFrameBandRepeatSides.Left:
                        RepeatVertical(source, result, band, sourceY0 + band.Thickness,
                            sourceY1 - band.Thickness, targetY0 + targetThicknessY,
                            targetY1 - targetThicknessY, targetX0, targetX0 + targetThicknessX,
                            band.RepeatPeriodKnots, true);
                        break;
                    case CarpetFrameBandRepeatSides.Right:
                        RepeatVertical(source, result, band, sourceY0 + band.Thickness,
                            sourceY1 - band.Thickness, targetY0 + targetThicknessY,
                            targetY1 - targetThicknessY, targetX1 - targetThicknessX, targetX1,
                            band.RepeatPeriodKnots, false);
                        break;
                }
            }
        }

        return result;
    }

    private static void RepeatHorizontal(KnotGrid source, KnotGrid target, CarpetFrameBandSuggestion band,
        int sourceAxisStart, int sourceAxisEnd,
        int targetAxisStart, int targetAxisEnd, int targetCrossStart, int targetCrossEnd,
        int sourcePeriod, bool fromTop)
    {
        var sourceLength = sourceAxisEnd - sourceAxisStart;
        var targetLength = targetAxisEnd - targetAxisStart;
        var targetThickness = targetCrossEnd - targetCrossStart;
        if (sourceLength <= 0 || targetLength <= sourceLength || targetThickness <= 0) return;
        if (sourcePeriod > sourceLength) return;
        var targetPeriod = sourcePeriod;
        var phase = FindHorizontalPhase(source, target, band, sourceAxisStart,
            targetAxisStart, targetAxisEnd, targetCrossStart, targetCrossEnd, sourcePeriod, fromTop);
        for (var y = targetCrossStart; y < targetCrossEnd; y++)
        for (var x = targetAxisStart; x < targetAxisEnd; x++)
        {
            var axisOffset = x - targetAxisStart;
            var patternOffset = (int)((long)((axisOffset + phase) % targetPeriod) * sourcePeriod / targetPeriod);
            var sourceX = sourceAxisStart + Math.Min(sourcePeriod - 1, patternOffset);
            var crossOffset = y - targetCrossStart;
            var sourceY = fromTop
                ? band.Inset + Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness))
                : source.Height - band.Inset - band.Thickness +
                  Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness));
            target.SetColorIndex(x, y, source.GetColorIndex(sourceX, sourceY));
        }
    }

    private static void RepeatVertical(KnotGrid source, KnotGrid target, CarpetFrameBandSuggestion band,
        int sourceAxisStart, int sourceAxisEnd,
        int targetAxisStart, int targetAxisEnd, int targetCrossStart, int targetCrossEnd,
        int sourcePeriod, bool fromLeft)
    {
        var sourceLength = sourceAxisEnd - sourceAxisStart;
        var targetLength = targetAxisEnd - targetAxisStart;
        var targetThickness = targetCrossEnd - targetCrossStart;
        if (sourceLength <= 0 || targetLength <= sourceLength || targetThickness <= 0) return;
        if (sourcePeriod > sourceLength) return;
        var targetPeriod = sourcePeriod;
        var phase = FindVerticalPhase(source, target, band, sourceAxisStart,
            targetAxisStart, targetAxisEnd, targetCrossStart, targetCrossEnd, sourcePeriod, fromLeft);
        for (var y = targetAxisStart; y < targetAxisEnd; y++)
        for (var x = targetCrossStart; x < targetCrossEnd; x++)
        {
            var axisOffset = y - targetAxisStart;
            var patternOffset = (int)((long)((axisOffset + phase) % targetPeriod) * sourcePeriod / targetPeriod);
            var sourceY = sourceAxisStart + Math.Min(sourcePeriod - 1, patternOffset);
            var crossOffset = x - targetCrossStart;
            var sourceX = fromLeft
                ? band.Inset + Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness))
                : source.Width - band.Inset - band.Thickness +
                  Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness));
            target.SetColorIndex(x, y, source.GetColorIndex(sourceX, sourceY));
        }
    }

    // Choose a cyclic motif phase that best matches the ordinary-resize corner pixels
    // immediately before and after the repeated straight segment. Protected corner patches
    // remain untouched; only the phase of the straight run is adjusted.
    private static int FindHorizontalPhase(KnotGrid source, KnotGrid target, CarpetFrameBandSuggestion band,
        int sourceAxisStart, int targetAxisStart, int targetAxisEnd,
        int targetCrossStart, int targetCrossEnd, int period, bool fromTop)
    {
        var bestPhase = 0;
        var bestMatches = -1;
        var targetThickness = targetCrossEnd - targetCrossStart;
        var targetLength = targetAxisEnd - targetAxisStart;
        for (var phase = 0; phase < period; phase++)
        {
            var matches = 0;
            for (var y = targetCrossStart; y < targetCrossEnd; y++)
            {
                var crossOffset = y - targetCrossStart;
                var sourceY = fromTop
                    ? band.Inset + Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness))
                    : source.Height - band.Inset - band.Thickness +
                      Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness));
                var firstX = sourceAxisStart + phase;
                var lastX = sourceAxisStart + ((phase + targetLength - 1) % period);
                if (targetAxisStart > 0 &&
                    source.GetColorIndex(firstX, sourceY) == target.GetColorIndex(targetAxisStart - 1, y))
                    matches++;
                if (targetAxisEnd < target.Width &&
                    source.GetColorIndex(lastX, sourceY) == target.GetColorIndex(targetAxisEnd, y))
                    matches++;
            }
            if (matches > bestMatches)
            {
                bestMatches = matches;
                bestPhase = phase;
            }
        }
        return bestPhase;
    }

    private static int FindVerticalPhase(KnotGrid source, KnotGrid target, CarpetFrameBandSuggestion band,
        int sourceAxisStart, int targetAxisStart, int targetAxisEnd,
        int targetCrossStart, int targetCrossEnd, int period, bool fromLeft)
    {
        var bestPhase = 0;
        var bestMatches = -1;
        var targetThickness = targetCrossEnd - targetCrossStart;
        var targetLength = targetAxisEnd - targetAxisStart;
        for (var phase = 0; phase < period; phase++)
        {
            var matches = 0;
            for (var x = targetCrossStart; x < targetCrossEnd; x++)
            {
                var crossOffset = x - targetCrossStart;
                var sourceX = fromLeft
                    ? band.Inset + Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness))
                    : source.Width - band.Inset - band.Thickness +
                      Math.Min(band.Thickness - 1, (int)((long)crossOffset * band.Thickness / targetThickness));
                var firstY = sourceAxisStart + phase;
                var lastY = sourceAxisStart + ((phase + targetLength - 1) % period);
                if (targetAxisStart > 0 &&
                    source.GetColorIndex(sourceX, firstY) == target.GetColorIndex(x, targetAxisStart - 1))
                    matches++;
                if (targetAxisEnd < target.Height &&
                    source.GetColorIndex(sourceX, lastY) == target.GetColorIndex(x, targetAxisEnd))
                    matches++;
            }
            if (matches > bestMatches)
            {
                bestMatches = matches;
                bestPhase = phase;
            }
        }
        return bestPhase;
    }

    // A scaled frame ring must retain a real, non-overlapping interval on both axes.
    // If a ring collapses or intersects another detected layer, leave that layer at the
    // ordinary nearest-neighbour resize rather than painting ambiguous overlapping repeats.
    private static HashSet<int> FindUnsafeTargetLayers(KnotGrid source, KnotGrid target,
        IReadOnlyList<CarpetFrameBandSuggestion> bands)
    {
        var targetRings = new List<(int Layer, (int X0, int Y0, int X1, int Y1)[] Strips)>();
        var unsafeLayers = new HashSet<int>();
        foreach (var band in bands)
        {
            if (band.Inset < 0 || band.Thickness <= 0 ||
                band.Inset + band.Thickness >= source.Width - band.Inset ||
                band.Inset + band.Thickness >= source.Height - band.Inset)
            {
                unsafeLayers.Add(band.LayerIndex);
                continue;
            }

            var x0 = ScaleBoundary(band.Inset, target.Width, source.Width);
            var x1 = ScaleBoundary(source.Width - band.Inset, target.Width, source.Width);
            var y0 = ScaleBoundary(band.Inset, target.Height, source.Height);
            var y1 = ScaleBoundary(source.Height - band.Inset, target.Height, source.Height);
            if (x1 <= x0 || y1 <= y0)
            {
                unsafeLayers.Add(band.LayerIndex);
                continue;
            }

            var thicknessX = Math.Max(1,
                ScaleBoundary(band.Inset + band.Thickness, target.Width, source.Width) - x0);
            var thicknessY = Math.Max(1,
                ScaleBoundary(band.Inset + band.Thickness, target.Height, source.Height) - y0);
            var topEnd = Math.Min(y1, y0 + thicknessY);
            var bottomStart = Math.Max(y0, y1 - thicknessY);
            var leftEnd = Math.Min(x1, x0 + thicknessX);
            var rightStart = Math.Max(x0, x1 - thicknessX);
            var strips = new List<(int X0, int Y0, int X1, int Y1)>
            {
                (x0, y0, x1, topEnd),
                (x0, bottomStart, x1, y1)
            };
            if (bottomStart > topEnd)
            {
                strips.Add((x0, topEnd, leftEnd, bottomStart));
                strips.Add((rightStart, topEnd, x1, bottomStart));
            }
            targetRings.Add((band.LayerIndex, strips.ToArray()));
        }

        // Compare the actual four strips of each ring, not their enclosing rectangles.
        // Nested rings naturally have overlapping bounding boxes but remain safe when
        // their colored bands are separated by a field gap.
        for (var i = 0; i < targetRings.Count; i++)
        for (var j = i + 1; j < targetRings.Count; j++)
        {
            var a = targetRings[i];
            var b = targetRings[j];
            var intersects = a.Strips.Any(first => b.Strips.Any(second =>
                first.X0 < second.X1 && second.X0 < first.X1 &&
                first.Y0 < second.Y1 && second.Y0 < first.Y1));
            if (!intersects) continue;
            unsafeLayers.Add(a.Layer);
            unsafeLayers.Add(b.Layer);
        }
        return unsafeLayers;
    }

    private static int ScaleBoundary(int value, int target, int original) =>
        (int)Math.Clamp(Math.Round((double)value * target / original, MidpointRounding.AwayFromZero), 0, target);
}
