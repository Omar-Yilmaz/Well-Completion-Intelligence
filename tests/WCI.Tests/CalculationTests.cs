using System.Text.Json;
using WCI.Calculations;
using Xunit;

namespace WCI.Tests;

public class CalculationTests
{
    [Fact] public void IdealRate_MatchesPrintedExample()
    {
        var f = WorkedExample.Input().Flow;
        Assert.Equal(3383.6, SkinCalculator.IdealRate(f), 1);
    }

    [Fact] public void CorrectedSc_IsArithmeticallyCorrect_PrintedValueIsWrong()
    {
        Assert.Equal(7.0833, SkinCalculator.CorrectedCompletionSkin(4.25, 25, 15), 3);
        Assert.NotEqual(6.88, SkinCalculator.CorrectedCompletionSkin(4.25, 25, 15), 2);
    }

    [Fact] public void WorkedExample_FullChain()
    {
        var r = CompletionEfficiencyCalculator.Run(WorkedExample.Input());
        Assert.True(r.IsValid);
        Assert.Equal(8.7833, r.TotalSkin, 3);
        Assert.Equal(1555.4, r.ActualRateStbd, 0);     // printed Q agrees with the CORRECT St
        Assert.Equal(540.1, r.DeltaPSkinPsi, 1);
        Assert.Equal(0.46, r.FlowEfficiencyFromPressure, 2);
        Assert.Equal(0.4597, r.FlowEfficiencyFromLog, 3);
        Assert.Equal(FlowEfficiencyClass.Impairment, r.Classification);
        Assert.Contains(r.Warnings, w => w.Contains("1/2 in"));   // 2-in perforation outside chart assumption
    }

    [Fact] public void Audit_FlagsPrintedInconsistencies()
    {
        var a = WorkedExample.Audit().ToDictionary(x => x.Item);
        Assert.True(a["Q ideal (STB/D)"].Agrees);
        Assert.True(a["Q actual (STB/D)"].Agrees);
        Assert.False(a["(Sc)cor = 4.25*25/15"].Agrees);
        Assert.False(a["St = Sfm+Sc+Spp"].Agrees);
        Assert.False(a["dPskin (psi)"].Agrees);
        Assert.False(a["FE"].Agrees);
    }

    [Fact] public void Hawkins_DamageIsPositive_StimulationNegative_NoChangeZero()
    {
        Assert.True(SkinCalculator.FormationSkin(100, 50, 3, 0.375) > 0);
        Assert.True(SkinCalculator.FormationSkin(100, 200, 3, 0.375) < 0);
        Assert.Equal(0, SkinCalculator.FormationSkin(100, 100, 3, 0.375), 12);
        Assert.Throws<ArgumentOutOfRangeException>(() => SkinCalculator.FormationSkin(100, 0, 3, 0.375));
    }

    [Fact] public void SkinConstants_AreNearlyReciprocal()
        => Assert.InRange(SkinCalculator.DarcyConstant * SkinCalculator.SkinConstant, 0.999, 1.001);

    [Fact] public void FE_TwoForms_AgreeWithinConstantMismatch()
    {
        var r = CompletionEfficiencyCalculator.Run(WorkedExample.Input());
        Assert.InRange(Math.Abs(r.FlowEfficiencyFromPressure - r.FlowEfficiencyFromLog), 0, 0.002);
    }

    [Fact] public void LookupMode_WithoutDataset_FailsInsteadOfInventing()
    {
        var i = WorkedExample.Input(); i.SppMode = ChartMode.Lookup;
        var r = CompletionEfficiencyCalculator.Run(i, new ChartRegistry());
        Assert.False(r.IsValid);
        Assert.Contains("no digitized data", r.Errors[0]);
    }

    [Fact] public void FullPenetration_SetsSppZero_WithoutChartReading()
    {
        var i = WorkedExample.Input();
        i.PerforatedThicknessFt = i.Flow.ThicknessFt;
        i.SppChartValue = null;
        var r = CompletionEfficiencyCalculator.Run(i);
        Assert.True(r.IsValid);
        Assert.Equal(0, r.Spp, 6);
    }

    [Fact] public void EfficiencyResult_RoundTripsThroughJsonWithTrace()
    {
        var original = CompletionEfficiencyCalculator.Run(WorkedExample.Input());
        var json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<EfficiencyResult>(json);
        Assert.NotNull(restored);
        Assert.Equal(original.Trace.Count, restored!.Trace.Count);
        Assert.Equal(original.Warnings.Count, restored.Warnings.Count);
        Assert.Equal(original.TotalSkin, restored.TotalSkin, 6);
    }

    [Fact] public void ChartDataset_InterpolatesButNeverExtrapolates()
    {
        var d = new ChartDataset { Id = "t", InterpolateBetweenCurves = false };
        d.Curves.Add(new ChartCurve { Key = 4, Points = { new[] { 0.0, 4.0 }, new[] { 10.0, 1.0 } } });
        var ok = d.Lookup(4, 5);
        Assert.Equal(ChartStatus.Ok, ok.Status);
        Assert.Equal(2.0, ok.Value!.Value, 6);                  // log-linear: sqrt(4*1)
        Assert.Equal(ChartStatus.OutOfRange, d.Lookup(4, 11).Status);
        Assert.Equal(ChartStatus.OutOfRange, d.Lookup(2, 5).Status);
    }

    [Fact] public void InvalidInputs_AreRejected()
    {
        var i = WorkedExample.Input(); i.PerforatedThicknessFt = 30;
        Assert.False(CompletionEfficiencyCalculator.Run(i).IsValid);
        i = WorkedExample.Input(); i.Flow.DrainageRadiusFt = 0.1;
        Assert.False(CompletionEfficiencyCalculator.Run(i).IsValid);
    }
}
