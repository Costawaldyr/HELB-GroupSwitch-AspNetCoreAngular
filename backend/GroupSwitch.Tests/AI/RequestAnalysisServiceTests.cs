using GroupSwitch.Business.AI.Exceptions;
using GroupSwitch.Business.AI.Interfaces;
using GroupSwitch.Business.AI.Models;
using GroupSwitch.Business.AI.Providers.Fake;
using GroupSwitch.Business.AI.Services;
using GroupSwitch.Business.Requests.Interfaces;
using GroupSwitch.Data.Entities;
using GroupSwitch.Data.Entities.Enums;
using Moq;
using Xunit;

namespace GroupSwitch.Tests.AI
{
	public class RequestAnalysisServiceTests
	{
		private const string Reason = "I must follow Advanced Programming but I would avoid Wednesday afternoon.";

		private static Mock<IChangeRequestService> ChangeRequestsReturning(ChangeRequest changeRequest)
		{
			Mock<IChangeRequestService> mock = new();
			mock.Setup(service => service.GetByIdAsync(changeRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(changeRequest);

			return mock;
		}

		[Fact]
		public async Task AnalyzeAsync_Should_SendOnlyTheReasonToTheAnalyzer()
		{
			ChangeRequest changeRequest = new() { Id = 7, StudentId = 42, Reason = Reason };
			Mock<IRequestAnalyzer> analyzer = new();
			analyzer
				.Setup(a => a.AnalyzeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new RequestAnalysis("summary", [], [], [], [], []));
			RequestAnalysisService service = new(ChangeRequestsReturning(changeRequest).Object, analyzer.Object);

			await service.AnalyzeAsync(7, CancellationToken.None);

			analyzer.Verify(a => a.AnalyzeAsync(Reason, It.IsAny<CancellationToken>()), Times.Once);
		}

		[Fact]
		public async Task AnalyzeAsync_Should_ReturnFakeAnalysis_When_NoProviderIsConfigured()
		{
			ChangeRequest changeRequest = new() { Id = 7, StudentId = 42, Reason = Reason };
			RequestAnalysisService service = new(ChangeRequestsReturning(changeRequest).Object, new FakeRequestAnalyzer());

			RequestAnalysis analysis = await service.AnalyzeAsync(7, CancellationToken.None);

			Assert.Contains("Simulated", analysis.Summary);
			Assert.NotEmpty(analysis.PointsToVerify);
		}

		[Fact]
		public async Task AnalyzeAsync_Should_PropagateUnavailable_And_LeaveTheRequestUntouched()
		{
			ChangeRequest changeRequest = new() { Id = 7, StudentId = 42, Reason = Reason, Status = ChangeRequestStatus.Pending };
			Mock<IRequestAnalyzer> analyzer = new();
			analyzer
				.Setup(a => a.AnalyzeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
				.ThrowsAsync(new AiAnalysisUnavailableException("down"));
			Mock<IChangeRequestService> changeRequests = ChangeRequestsReturning(changeRequest);
			RequestAnalysisService service = new(changeRequests.Object, analyzer.Object);

			await Assert.ThrowsAsync<AiAnalysisUnavailableException>(() => service.AnalyzeAsync(7, CancellationToken.None));

			// The analysis never decides nor mutates anything: ordinary request handling is not involved.
			Assert.Equal(ChangeRequestStatus.Pending, changeRequest.Status);
			changeRequests.Verify(requests => requests.ApproveAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
			changeRequests.Verify(requests => requests.RejectAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
		}
	}
}
