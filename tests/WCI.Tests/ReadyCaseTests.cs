using WCI.Core;
using WCI.Schematics;
using Xunit;

namespace WCI.Tests;

public class ReadyCaseTests
{
    [Fact]
    public void AllReadyCases_ValidateWithoutErrors_EvaluateAndBuildDetailedSchematics()
    {
        var eng = new RecommendationEngine(new CodeKnowledge());
        Assert.True(ReadyCases.All.Count >= 7);

        foreach (var rc in ReadyCases.All)
        {
            var input = rc.CreateInput();
            var issues = WellValidator.Validate(input);
            Assert.DoesNotContain(issues, i => i.Level == IssueLevel.Error);

            var res = eng.Evaluate(input);
            Assert.NotNull(res.Primary);

            var model = SchematicBuilder.Build(input, res.Primary!);
            Assert.False(model.Conceptual);
            var svg = SvgExporter.ToSvg(model);
            Assert.StartsWith("<svg", svg);
            Assert.Contains("pat-cement", svg);
            Assert.Contains("UNIVERSITY OF KIRKUK", svg);
        }
    }
}
