# Smart resize behavior

When a region uses **PreserveAspect**, the motif is centered inside its scaled destination rectangle without stretching. The letterboxed area keeps the nearest-neighbor base-map pixels, so surrounding field and frame colors are not replaced with a single corner color. All writes remain palette-index exact; no smoothing or color blending is used.

The vertical border repeat test also verifies that the complete source strip is repeated in order along its long axis, while its thickness is scaled.
