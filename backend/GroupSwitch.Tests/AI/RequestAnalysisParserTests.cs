using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.AI.Services;
using Xunit;

namespace GroupSwitch.Tests.AI
{
	public class RequestAnalysisParserTests
	{
		[Fact]
		public void TryParse_Should_ReturnCleanedAnalysis_When_JsonIsValid()
		{
			string json = """
				{"summary":"  Avoid Wednesday afternoon.  ","preferences":["no Wednesday afternoon",""],
				 "mandatoryConstraints":["follow Advanced Programming"],"mentionedActivities":["Advanced Programming","Maths B2"],
				 "pointsToVerify":["course present in the target group"],"missingInformation":[]}
				""";

			bool parsed = RequestAnalysisParser.TryParse(json, out RequestAnalysis? analysis);

			Assert.True(parsed);
			Assert.Equal("Avoid Wednesday afternoon.", analysis!.Summary);
			Assert.Equal(new[] { "no Wednesday afternoon" }, analysis.Preferences);
			Assert.Equal(new[] { "follow Advanced Programming" }, analysis.MandatoryConstraints);
			Assert.Equal(2, analysis.MentionedActivities.Count);
			Assert.Empty(analysis.MissingInformation);
		}

		[Theory]
		[InlineData("this is not json")]
		[InlineData("{}")]
		[InlineData("""{"summary":"   "}""")]
		[InlineData("null")]
		[InlineData("""{"summary":["not","a","string"]}""")]
		public void TryParse_Should_Reject_When_JsonIsMalformedOrIncomplete(string json)
		{
			bool parsed = RequestAnalysisParser.TryParse(json, out RequestAnalysis? analysis);

			Assert.False(parsed);
			Assert.Null(analysis);
		}

		[Fact]
		public void TryParse_Should_BoundListsAndTexts_When_ModelAnswersTooMuch()
		{
			string tooLong = new('x', RequestAnalysisParser.MaximumTextLength + 50);
			string items = string.Join(",", Enumerable.Range(0, 20).Select(index => $"\"item {index}\""));
			string json = $$"""{"summary":"{{tooLong}}","preferences":[{{items}}]}""";

			RequestAnalysisParser.TryParse(json, out RequestAnalysis? analysis);

			Assert.Equal(RequestAnalysisParser.MaximumListItems, analysis!.Preferences.Count);
			Assert.True(analysis.Summary.Length <= RequestAnalysisParser.MaximumTextLength + 1);
		}
	}
}
