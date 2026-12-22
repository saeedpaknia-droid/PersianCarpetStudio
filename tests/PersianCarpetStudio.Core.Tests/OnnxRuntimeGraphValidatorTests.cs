using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxRuntimeGraphValidatorTests
{
    [Fact]
    public void ValidateMetadata_AcceptsExactContractWithDynamicSpatialDimensions()
    {
        var result = OnnxRuntimeGraphValidator.ValidateMetadata(
            Inputs(
                ("palette_indices", typeof(long), [1, -1, -1]),
                ("palette_rgba", typeof(float), [1, -1, 4]),
                ("target_size", typeof(long), [1, 2])),
            Outputs(("palette_logits", typeof(float), [1, -1, -1, -1])));

        Assert.True(result.IsValid, result.Error);
    }

    [Fact]
    public void ValidateMetadata_RejectsMissingInput()
    {
        var inputs = Inputs(
            ("palette_indices", typeof(long), [1, -1, -1]),
            ("target_size", typeof(long), [1, 2]));

        var result = OnnxRuntimeGraphValidator.ValidateMetadata(
            inputs,
            Outputs(("palette_logits", typeof(float), [1, -1, -1, -1])));

        Assert.False(result.IsValid);
        Assert.Contains("exactly 3", result.Error);
    }

    [Fact]
    public void ValidateMetadata_RejectsWrongElementType()
    {
        var result = OnnxRuntimeGraphValidator.ValidateMetadata(
            Inputs(
                ("palette_indices", typeof(int), [1, -1, -1]),
                ("palette_rgba", typeof(float), [1, -1, 4]),
                ("target_size", typeof(long), [1, 2])),
            Outputs(("palette_logits", typeof(float), [1, -1, -1, -1])));

        Assert.False(result.IsValid);
        Assert.Contains("element type", result.Error);
    }

    [Fact]
    public void ValidateMetadata_RejectsWrongFixedDimension()
    {
        var result = OnnxRuntimeGraphValidator.ValidateMetadata(
            Inputs(
                ("palette_indices", typeof(long), [1, -1, -1]),
                ("palette_rgba", typeof(float), [1, -1, 3]),
                ("target_size", typeof(long), [1, 2])),
            Outputs(("palette_logits", typeof(float), [1, -1, -1, -1])));

        Assert.False(result.IsValid);
        Assert.Contains("dimension 2", result.Error);
    }

    [Fact]
    public void ValidateModel_RejectsMissingModelFileWithoutThrowing()
    {
        var result = OnnxRuntimeGraphValidator.ValidateModel(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "missing.onnx"));

        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
    }

    private static IReadOnlyDictionary<string, OnnxRuntimeTensorMetadata> Inputs(
        params (string Name, Type Type, int[] Dimensions)[] tensors) =>
        tensors.ToDictionary(
            tensor => tensor.Name,
            tensor => new OnnxRuntimeTensorMetadata(tensor.Name, tensor.Type, tensor.Dimensions));

    private static IReadOnlyDictionary<string, OnnxRuntimeTensorMetadata> Outputs(
        params (string Name, Type Type, int[] Dimensions)[] tensors) =>
        tensors.ToDictionary(
            tensor => tensor.Name,
            tensor => new OnnxRuntimeTensorMetadata(tensor.Name, tensor.Type, tensor.Dimensions));
}
