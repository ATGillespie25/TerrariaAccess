#nullable enable
using ScreenReaderMod.Common.Config;

namespace ScreenReaderMod.Common.Services;

/// <summary>
/// Helper for hearing loss mode that determines which waveform to use based on pan direction.
/// </summary>
internal static class HearingModeHelper
{
    /// <summary>
    /// Returns the waveform to use based on pan direction and hearing loss config.
    /// </summary>
    /// <param name="pan">The pan value from -1 (left) to 1 (right).</param>
    /// <returns>The appropriate waveform type for the given pan direction.</returns>
    public static WaveformType GetWaveformForPan(float pan)
    {
        if (!HearingLossConfig.IsEnabled)
        {
            return WaveformType.Sine;
        }

        // pan < 0 = sound is on the LEFT
        // pan > 0 = sound is on the RIGHT
        bool soundIsOnAffectedSide = HearingLossConfig.Instance?.AffectedEar switch
        {
            AffectedEar.Left => pan < 0f,
            AffectedEar.Right => pan > 0f,
            _ => false
        };

        return soundIsOnAffectedSide
            ? HearingLossConfig.GetAlternateWaveformType()
            : WaveformType.Sine;
    }

    /// <summary>
    /// Returns true if hearing loss mode is enabled.
    /// </summary>
    public static bool IsEnabled => HearingLossConfig.IsEnabled;
}
