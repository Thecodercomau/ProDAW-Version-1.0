using System;
using System.Linq;
using ProDAW.Core.Models;

namespace ProDAW.AI;

public sealed class MasteringEngine
{
    public MasteringAnalysis Analyze(float[] left, float[] right, int sampleRate)
    {
        var lufs = EstimateLufs(left, right);
        // compute peak and RMS using double precision for stability
        double peak = Math.Max(left.Max(x => Math.Abs((double)x)), right.Max(x => Math.Abs((double)x)));
        double rms = Math.Sqrt(left.Select(x => (double)x * (double)x).Concat(right.Select(x => (double)x * (double)x)).Average());
        var correlation = StereoCorrelation(left, right);
        var genre = DetectGenre(lufs, peak, rms);

        return new MasteringAnalysis
        {
            IntegratedLufs = lufs,
            PeakDb = 20 * Math.Log10(peak + 1e-10),
            RmsDb = 20 * Math.Log10(rms + 1e-10),
            DynamicRangeDb = 20 * Math.Log10(peak / (rms + 1e-10)),
            StereoCorrelation = correlation,
            DetectedGenre = genre
        };
    }

    public MasteringSettings SuggestSettings(MasteringAnalysis analysis, MasteringPlatform platform)
    {
        var targetLufs = platform switch
        {
            MasteringPlatform.Spotify => -14.0,
            MasteringPlatform.AppleMusic => -16.0,
            MasteringPlatform.YouTube => -14.0,
            MasteringPlatform.SoundCloud => -12.0,
            MasteringPlatform.Cd => -9.0,
            _ => -14.0
        };

        return new MasteringSettings
        {
            TargetLufs = targetLufs,
            GainAdjustmentDb = targetLufs - analysis.IntegratedLufs,
            StereoWidth = analysis.StereoCorrelation < 0.5 ? 1.15 : 1.0,
            HighShelfDb = analysis.DetectedGenre.Contains("edm", StringComparison.OrdinalIgnoreCase) ? 1.5 : 0.5,
            LowShelfDb = 0.5,
            LimiterCeilingDb = -1.0,
            MultibandCompression = analysis.DynamicRangeDb > 12
        };
    }

    public void ApplyMastering(float[] left, float[] right, MasteringSettings settings)
    {
        var gain = (float)Math.Pow(10, settings.GainAdjustmentDb / 20);
        for (var i = 0; i < left.Length; i++)
        {
            left[i] = SoftLimit(left[i] * gain, settings.LimiterCeilingDb);
            right[i] = SoftLimit(right[i] * gain * (float)settings.StereoWidth, settings.LimiterCeilingDb);
        }
    }

    private static float SoftLimit(float sample, double ceilingDb)
    {
        var ceiling = (float)Math.Pow(10, ceilingDb / 20);
        return Math.Sign(sample) * Math.Min(Math.Abs(sample), ceiling);
    }

    private static double EstimateLufs(float[] left, float[] right)
    {
        var sum = 0.0;
        var count = Math.Min(left.Length, right.Length);
        for (var i = 0; i < count; i++)
            sum += (left[i] * left[i] + right[i] * right[i]) * 0.5;
        return -0.691 + 10 * Math.Log10(sum / count + 1e-12);
    }

    private static float StereoCorrelation(float[] left, float[] right)
    {
        var n = Math.Min(left.Length, right.Length);
        if (n == 0) return 1f;
        double sumL = 0, sumR = 0, sumLR = 0, sumL2 = 0, sumR2 = 0;
        for (var i = 0; i < n; i++)
        {
            sumL += left[i]; sumR += right[i];
            sumLR += left[i] * right[i];
            sumL2 += left[i] * left[i];
            sumR2 += right[i] * right[i];
        }
        var denom = Math.Sqrt(sumL2 * sumR2);
        return denom < 1e-10 ? 1f : (float)(sumLR / denom);
    }

    private static string DetectGenre(double lufs, double peak, double rms) =>
        peak > 0.95 && lufs > -10 ? "EDM" :
        rms < 0.1 ? "Ambient" :
        lufs < -16 ? "Acoustic" : "Pop";
}

public sealed class MasteringAnalysis
{
    public double IntegratedLufs { get; set; }
    public double PeakDb { get; set; }
    public double RmsDb { get; set; }
    public double DynamicRangeDb { get; set; }
    public float StereoCorrelation { get; set; }
    public string DetectedGenre { get; set; } = "";
}

public sealed class MasteringSettings
{
    public double TargetLufs { get; set; }
    public double GainAdjustmentDb { get; set; }
    public double StereoWidth { get; set; } = 1.0;
    public double HighShelfDb { get; set; }
    public double LowShelfDb { get; set; }
    public double LimiterCeilingDb { get; set; } = -1.0;
    public bool MultibandCompression { get; set; }
}
