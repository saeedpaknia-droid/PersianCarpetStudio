using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>Extension contract for a trained reconstruction model. No model is bundled yet.</summary>
public interface IMapReconstructionEngine
{
    string Name { get; }
    bool IsAvailable { get; }
    Task<CarpetDocument> ReconstructAsync(CarpetDocument source, int targetWidth, int targetHeight, CancellationToken cancellationToken = default);
}
