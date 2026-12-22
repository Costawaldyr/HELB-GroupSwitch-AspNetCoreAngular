using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.AI.Providers.Groq;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace GroupSwitch.Tests.AI
{
	// No real call to Groq: a stub handler answers instead of the network.
	public class GroqRequestAnalyzerTests
	{
		private sealed class StubHandler : HttpMessageHandler
		{
			private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

			public string? LastRequestBody { get; private set; }

			public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
			{
				_respond = respond;
			}

			protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
			{
				LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
				return _respond(request);
			}
		}

		private static HttpResponseMessage Json(HttpStatusCode status, string body)
		{
			return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
		}

		private static string Wrap(string content)
		{
			return JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } });
		}

		private static GroqRequestAnalyzer CreateAnalyzer(StubHandler handler)
		{
			HttpClient client = new(handler) { BaseAddress = new Uri("https://api.groq.com/openai/v1/") };

			return new GroqRequestAnalyzer(client, Options.Create(new GroqOptions { ApiKey = "test-key" }), NullLogger<GroqRequestAnalyzer>.Instance);
		}

		[Fact]
		public async Task AnalyzeAsync_Should_ReturnAnalysis_When_GroqAnswersWithValidJson()
		{
			string content = """{"summary":"Wants an earlier group.","preferences":["mornings"],"mandatoryConstraints":[],"mentionedActivities":[],"pointsToVerify":[],"missingInformation":[]}""";
			StubHandler handler = new(_ => Json(HttpStatusCode.OK, Wrap(content)));

			RequestAnalysis result = await CreateAnalyzer(handler).AnalyzeAsync("I would like an earlier group", CancellationToken.None);

			Assert.Equal("Wants an earlier group.", result.Summary);
			Assert.Equal(new[] { "mornings" }, result.Preferences);
		}

		[Fact]
		public async Task AnalyzeAsync_Should_SendTheRequestText_AskForJson_And_NeverPutTheKeyInTheBody()
		{
			StubHandler handler = new(_ => Json(HttpStatusCode.OK, Wrap("""{"summary":"ok"}""")));

			await CreateAnalyzer(handler).AnalyzeAsync("my free text", CancellationToken.None);

			Assert.NotNull(handler.LastRequestBody);
			Assert.Contains("my free text", handler.LastRequestBody);
			Assert.Contains("json_schema", handler.LastRequestBody);
			Assert.DoesNotContain("test-key", handler.LastRequestBody);
		}

		[Fact]
		public async Task AnalyzeAsync_Should_ThrowUnavailable_When_AnswerIsMalformed()
		{
			StubHandler handler = new(_ => Json(HttpStatusCode.OK, Wrap("this is not json")));

			await Assert.ThrowsAsync<AiAnalysisUnavailableException>(
				() => CreateAnalyzer(handler).AnalyzeAsync("text", CancellationToken.None));
		}

		[Fact]
		public async Task AnalyzeAsync_Should_ThrowUnavailable_When_EnvelopeHasNoChoices()
		{
			StubHandler handler = new(_ => Json(HttpStatusCode.OK, """{"choices":[]}"""));

			await Assert.ThrowsAsync<AiAnalysisUnavailableException>(
				() => CreateAnalyzer(handler).AnalyzeAsync("text", CancellationToken.None));
		}

		[Fact]
		public async Task AnalyzeAsync_Should_ReportBusyService_When_GroqRateLimits()
		{
			StubHandler handler = new(_ => Json(HttpStatusCode.TooManyRequests, """{"error":{"message":"secret provider detail"}}"""));

			AiAnalysisUnavailableException exception = await Assert.ThrowsAsync<AiAnalysisUnavailableException>(
				() => CreateAnalyzer(handler).AnalyzeAsync("text", CancellationToken.None));

			Assert.Contains("busy", exception.Message);
			Assert.DoesNotContain("secret provider detail", exception.Message);
		}

		[Fact]
		public async Task AnalyzeAsync_Should_ThrowUnavailable_When_NetworkFails()
		{
			StubHandler handler = new(_ => throw new HttpRequestException("network down"));

			await Assert.ThrowsAsync<AiAnalysisUnavailableException>(
				() => CreateAnalyzer(handler).AnalyzeAsync("text", CancellationToken.None));
		}
	}
}
