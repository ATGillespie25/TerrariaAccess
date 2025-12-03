#nullable enable
using System.ComponentModel;
using ScreenReaderMod.Common.Services;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ScreenReaderMod.Common.Config;

/// <summary>
/// Specifies which ear has hearing loss for waveform differentiation.
/// </summary>
public enum AffectedEar
{
    /// <summary>Hearing loss mode disabled.</summary>
    None,
    /// <summary>Left ear has hearing loss - sounds on the left will use alternate waveform.</summary>
    Left,
    /// <summary>Right ear has hearing loss - sounds on the right will use alternate waveform.</summary>
    Right
}

/// <summary>
/// The alternate waveform type to use for sounds on the affected ear side.
/// </summary>
public enum AlternateWaveform
{
    /// <summary>Square wave - harsh, buzzy sound.</summary>
    Square,
    /// <summary>Triangle wave - softer, mellower sound.</summary>
    Triangle,
    /// <summary>Sawtooth wave - bright, buzzy sound.</summary>
    Sawtooth
}

/// <summary>
/// Configuration for hearing loss assistance features.
/// When enabled, sounds on the affected ear side will use a different waveform
/// to help users with unilateral hearing loss determine sound direction.
/// </summary>
public class HearingLossConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("HearingLossHeader")]
    [DefaultValue(AffectedEar.None)]
    public AffectedEar AffectedEar { get; set; } = AffectedEar.None;

    [DefaultValue(AlternateWaveform.Sawtooth)]
    public AlternateWaveform Waveform { get; set; } = AlternateWaveform.Sawtooth;

    /// <summary>
    /// Gets the current config instance.
    /// </summary>
    public static HearingLossConfig? Instance => ModContent.GetInstance<HearingLossConfig>();

    /// <summary>
    /// Returns true if hearing loss mode is enabled.
    /// </summary>
    public static bool IsEnabled => Instance?.AffectedEar != AffectedEar.None;

    /// <summary>
    /// Converts the configured AlternateWaveform to a WaveformType.
    /// </summary>
    public static WaveformType GetAlternateWaveformType()
    {
        return Instance?.Waveform switch
        {
            AlternateWaveform.Square => WaveformType.Square,
            AlternateWaveform.Triangle => WaveformType.Triangle,
            AlternateWaveform.Sawtooth => WaveformType.Sawtooth,
            _ => WaveformType.Sawtooth
        };
    }
}
