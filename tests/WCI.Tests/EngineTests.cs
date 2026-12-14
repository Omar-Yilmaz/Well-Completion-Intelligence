using WCI.Core;
using WCI.Schematics;
using Xunit;

namespace WCI.Tests;

public class EngineTests
{
    private static RecommendationEngine Engine() => new(new CodeKnowledge());
    private static WellInput Base() => new() { WellName = "T-1", MdFt = 8000, Lithology = Lithology.Sandstone };

    [Fact] public void S1_SandProducingSandstone_ComparesSandControlOptions_AndRequestsData()
    {
        var w = Base(); w.Sand = true; w.Consolidation = Consolidation.Unconsolidated;
        var r = Engine().Evaluate(w);
        var a = r.Layers[Layer.Interface];
        Assert.Equal(LayerStatus.Ambiguous, a.Status);
        Assert.Contains(a.Ranked.Take(3), x => x.Option.Id == "A.SCREEN");
        Assert.Contains(a.Ranked.Take(3), x => x.Option.Id == "A.CASED");
        Assert.Contains(a.Ranked.Take(3), x => x.Option.Id == "A.PERFLINER");
        Assert.True(a.Ranked.First(x => x.Option.Id == "A.OPEN").Score < 0);
        Assert.Contains(r.Missing, m => m.Id == "Q-SAND2");
        Assert.Equal(OverallStatus.Provisional, r.Status);
    }

    [Fact] public void S2_StableCarbonate_SingleZone_OpenHoleTop()
    {
        var w = Base(); w.Lithology = Lithology.Carbonate;
        var r = Engine().Evaluate(w);
        Assert.Equal("A.OPEN", r.Layers[Layer.Interface].Top!.Option.Id);
        Assert.Equal(LayerStatus.NotApplicable, r.Layers[Layer.Perforation].Status);
        Assert.Equal("C.SINGLE", r.Layers[Layer.Zonal].Top!.Option.Id);
        Assert.Equal(OverallStatus.Recommended, r.Status);
    }

    [Fact] public void S2b_MandatoryIsolation_ExcludesOpenHole_AndNoScoreCanOverride()
    {
        var w = Base(); w.Lithology = Lithology.Carbonate; w.IsolationMandatory = true;
        var r = Engine().Evaluate(w);
        Assert.Contains(r.Layers[Layer.Interface].Rejected, x => x.Option.Id == "A.OPEN");
        Assert.DoesNotContain(r.Layers[Layer.Interface].Ranked, x => x.Option.Id == "A.OPEN");
    }

    [Fact] public void S3_ExcessWater_SelectiveControl_FavorsCasedAndPerfLiner()
    {
        var w = Base(); w.ExcessWater = true; w.SelectiveStimulation = true; w.ZonalIsolation = true;
        var a = Engine().Evaluate(w).Layers[Layer.Interface];
        var top2 = a.Ranked.Take(2).Select(x => x.Option.Id).ToHashSet();
        Assert.Contains("A.CASED", top2); Assert.Contains("A.PERFLINER", top2);
        Assert.True(a.Ranked.First(x => x.Option.Id == "A.OPEN").Score < 0);
        Assert.True(a.Ranked.First(x => x.Option.Id == "A.SCREEN").Score < 0);
    }

    [Fact] public void S4_TwoZones_Simultaneous_RejectsAlternateTripleSingle()
    {
        var w = Base(); w.ZoneCount = 2; w.SimultaneousProduction = true; w.IndependentMonitoring = true; w.ZoneSpecificWorkover = true;
        var z = Engine().Evaluate(w).Layers[Layer.Zonal];
        foreach (var id in new[] { "C.ALTERNATE", "C.TRIPLE", "C.SINGLE" }) Assert.Contains(z.Rejected, x => x.Option.Id == id);
        Assert.Contains(z.Ranked.Take(3), x => x.Option.Id == "C.DUAL_PARALLEL");
    }

    [Fact] public void S4b_TwoZones_Alternate_PicksAlternateCompletion()
    {
        var w = Base(); w.ZoneCount = 2; w.SimultaneousProduction = false;
        Assert.Equal("C.ALTERNATE", Engine().Evaluate(w).Layers[Layer.Zonal].Top!.Option.Id);
    }

    [Fact] public void S4c_LiftInAllZones_ExcludesSingleStringDuals()
    {
        var w = Base(); w.ZoneCount = 2; w.LiftRequiredInAllZones = true;
        var z = Engine().Evaluate(w).Layers[Layer.Zonal];
        Assert.Contains(z.Rejected, x => x.Option.Id == "C.DUAL_SS_SP");
    }

    [Fact] public void S5_LowPressure_EvaluatesGasLift_ButFlagsMissingFeasibilityData()
    {
        var w = Base(); w.LowPressure = true; w.ArtificialLift = true;
        var r = Engine().Evaluate(w);
        Assert.Equal("B.GASLIFT", r.Layers[Layer.Flow].Top!.Option.Id);
        Assert.Contains(r.Missing, m => m.Id == "Q-GAS");
        Assert.Contains(r.Primary!.Warnings, x => x.Contains("Gas-lift"));
    }

    [Fact] public void LiftNone_ExcludesGasLiftAndPump()
    {
        var w = Base(); w.LiftType = LiftType.None; w.LowPressure = true;
        var f = Engine().Evaluate(w).Layers[Layer.Flow];
        Assert.Contains(f.Rejected, x => x.Option.Id == "B.GASLIFT");
        Assert.Contains(f.Rejected, x => x.Option.Id == "B.PUMP");
    }

    [Fact] public void NoDiscriminatingInput_IsUnconstrained_NotArbitrary()
    {
        var r = Engine().Evaluate(Base());
        Assert.Equal(LayerStatus.Unconstrained, r.Layers[Layer.Interface].Status);
        Assert.Null(r.Layers[Layer.Interface].Top);
    }

    [Fact] public void UnknownLithology_WithAmbiguity_IsInsufficientInformation()
    {
        var w = new WellInput { WellName = "X", Sand = true };   // lithology + consolidation unknown
        var r = Engine().Evaluate(w);
        Assert.Equal(OverallStatus.InsufficientInformation, r.Status);
        Assert.Null(r.Primary);
    }

    [Fact] public void Perforating_BulletExcludedThroughTubingAndHardRock()
    {
        var w = Base(); w.ExcessWater = true; w.SelectiveStimulation = true; w.ThroughTubing = true; w.CompressiveStrengthPsi = 8000;
        var r = Engine().Evaluate(w);
        var e = r.Layers[Layer.Perforation];
        Assert.Contains(e.Rejected, x => x.Option.Id == "E.BULLET");
    }

    [Fact] public void Explanation_IsGeneratedFromFiredRules_WithPageReferences()
    {
        var w = Base(); w.Sand = true; w.Consolidation = Consolidation.Unconsolidated; w.SandSeverity = SandSeverity.Severe;
        var eng = Engine(); var r = eng.Evaluate(w);
        var ex = eng.Explain(r, r.Primary!);
        Assert.NotEmpty(ex.Supporting);
        Assert.All(ex.Supporting, s => Assert.Contains("p.", s));
        Assert.Contains(ex.FurtherEvaluation, s => s.Contains("NOT in the PDF"));
    }

    [Fact] public void Validator_CatchesGeometryErrors()
    {
        var w = Base(); w.ProdCasingIdIn = 6.0; w.TubingOdIn = 6.5; w.TvdFt = 9000;
        var issues = WellValidator.Validate(w);
        Assert.Contains(issues, i => i.Level == IssueLevel.Error && i.Message.Contains("Tubing OD"));
        Assert.Contains(issues, i => i.Level == IssueLevel.Error && i.Message.Contains("TVD"));
    }

    [Fact] public void Schematic_BuildsForEveryZonalConfiguration_AndExportsSvg()
    {
        var k = new CodeKnowledge();
        var w = Base(); w.ZoneCount = 4;
        for (int i = 0; i < 4; i++) { w.Zones[i].TopFt = 6000 + i * 300; w.Zones[i].BottomFt = 6150 + i * 300; }
        foreach (var z in k.Options.Where(o => o.Layer == Layer.Zonal))
            foreach (var a in new[] { "A.CASED", "A.OPEN", "A.SCREEN", "A.PERFLINER" })
            {
                var m = SchematicBuilder.Build(w, new AssemblyCandidate { Label = "t", InterfaceId = a, ZonalId = z.Id });
                var svg = SvgExporter.ToSvg(m);
                Assert.StartsWith("<svg", svg); Assert.False(m.Conceptual);
            }
        foreach (var f in k.Options.Where(o => o.Layer == Layer.Flow))
        {
            var w1 = Base(); w1.Zones[0].TopFt = 6000; w1.Zones[0].BottomFt = 6100;
            Assert.StartsWith("<svg", SvgExporter.ToSvg(SchematicBuilder.Build(w1, new AssemblyCandidate { Label = "t", InterfaceId = "A.CASED", FlowId = f.Id, ZonalId = "C.SINGLE" })));
        }
    }

    [Fact] public void Schematic_WithoutDepths_IsMarkedConceptual()
    {
        var m = SchematicBuilder.Build(Base(), new AssemblyCandidate { Label = "t", InterfaceId = "A.CASED", ZonalId = "C.SINGLE" });
        Assert.True(m.Conceptual); Assert.Contains("NOT TO SCALE", m.ScaleNote);
    }

    [Fact] public void EveryRule_ReferencesAnExistingOption_AndEveryOptionEquipmentExists()
    {
        var k = new CodeKnowledge();
        var ids = k.Options.Select(o => o.Id).ToHashSet();
        Assert.All(k.Rules, r => Assert.Contains(r.OptionId, ids));
        var eq = k.Equipment.Select(e => e.Id).ToHashSet();
        Assert.All(k.Options.SelectMany(o => o.EquipmentIds), id => Assert.Contains(id, eq));
        Assert.Equal(k.Rules.Count, k.Rules.Select(r => r.Id).Distinct().Count());
    }
}
