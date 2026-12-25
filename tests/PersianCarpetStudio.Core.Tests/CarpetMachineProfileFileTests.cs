using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMachineProfileFileTests
{
    [Fact]
    public void SerializeAndParse_RoundTripsProfile()
    {
        var profile = new CarpetMachineProfile
        {
            Name = "Loom A",
            OriginXMillimeters = 12.5,
            OriginYMillimeters = 8,
            ReverseXAxis = true,
            MaximumWorkWidthMillimeters = 1800,
            MaximumWorkHeightMillimeters = 900,
            StitchFeedRateMillimetersPerMinute = 6500
        };

        var parsed = CarpetMachineProfileFile.Parse(CarpetMachineProfileFile.Serialize(profile));

        Assert.Equal(profile, parsed);
    }

    [Fact]
    public void Parse_RejectsUnsupportedVersionAndUnknownFields()
    {
        Assert.Throws<FormatException>(() => CarpetMachineProfileFile.Parse(
            """{"format":"PersianCarpetStudio.MachineProfile","version":2,"profile":{}}"""));
        Assert.Throws<FormatException>(() => CarpetMachineProfileFile.Parse(
            """{"format":"PersianCarpetStudio.MachineProfile","version":1,"profile":{"name":"x","unexpected":true}}"""));
    }

    [Fact]
    public void Serialize_RejectsInvalidProfile()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetMachineProfileFile.Serialize(new CarpetMachineProfile
            {
                MaximumWorkWidthMillimeters = 0
            }));
    }
}
