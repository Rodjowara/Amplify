namespace Maestro.Core.Models;

public class AmpTuning
{
    public float? VolumeDb { get; init; }
    public float? GainDb { get; init; }
    public float? DelayMs { get; init; }
    public bool? Phase { get; init; }
    public bool? Muted { get; init; }
    public bool? Left { get; init; }
    public bool? Right { get; init; }
    public bool? Woofer { get; init; }
    public bool? WooferExists { get; init; }
    public bool? Solo { get; init; }
    public bool? SoloExists { get; init; }
    public float? CrossoverHz { get; init; }
    public Dictionary<uint, int> EqGainsDb { get; init; } = [];
}
