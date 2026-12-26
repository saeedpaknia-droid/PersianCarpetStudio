namespace PersianCarpetStudio.Core;

/// <summary>Physical-length conversions for WPF device-independent coordinates.</summary>
public static class CarpetPrintUnits
{
    /// <summary>Converts millimeters to WPF device-independent pixels (96 DIPs per inch).</summary>
    public static double MillimetersToDip(double millimeters)
    {
        if (!double.IsFinite(millimeters) || millimeters < 0)
            throw new ArgumentOutOfRangeException(nameof(millimeters));

        var dip = millimeters * 96d / 25.4d;
        if (!double.IsFinite(dip))
            throw new ArgumentOutOfRangeException(nameof(millimeters), "The converted WPF length exceeds the supported numeric range.");

        return dip;
    }
}
