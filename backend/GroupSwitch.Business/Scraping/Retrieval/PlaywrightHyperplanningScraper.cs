using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using GroupSwitch.Business.Scraping.Interfaces;
using GroupSwitch.Business.Scraping.Models;
using GroupSwitch.Business.Scraping.Parsing;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace GroupSwitch.Business.Scraping.Retrieval
{
    public class PlaywrightHyperplanningScraper : IHyperplanningScraper
    {
        private const string GroupNotDisplayedMessage = "The displayed group does not match the requested group.";
        private const string UnreadableWeekMessage = "The displayed week is unreadable.";
        private const string WeekNotInCalendarMessage = "The week does not exist in the calendar.";
        private const string WeekNotDisplayedFormat = "The displayed week ({0}) does not match the requested week.";
        private const char LineSeparator = '\n';

        private readonly ResponseClassifier _classifier = new();
        private readonly FailedWeekRetrier _failedWeekRetrier = new();
        private readonly HyperplanningSettings _settings;
        private readonly IGroupListParser _groupListParser;

        public PlaywrightHyperplanningScraper(IGroupListParser groupListParser, IOptions<HyperplanningSettings> settings)
        {
            _groupListParser = groupListParser;
            _settings = settings.Value;
        }

        public async Task<IReadOnlyList<string>> GetGroupNamesAsync(CancellationToken cancellationToken)
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await LaunchBrowserAsync(playwright);
            var hyperplanningPage = await OpenPageAsync(browser);

            var groupListJson = await hyperplanningPage.OpenGroupListAsync(cancellationToken);

            return _groupListParser.ParseNames(groupListJson).ToList();
        }

        public async IAsyncEnumerable<WeekRetrieval> ScrapeAsync(
            IReadOnlyCollection<string> groupNames,
            IReadOnlyCollection<int> weeks,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var sortedWeeks = weeks.Distinct().OrderBy(week => week).ToList();
            var pendingGroups = new ConcurrentQueue<string>(groupNames);
            var results = Channel.CreateUnbounded<WeekRetrieval>();

            using var playwright = await Playwright.CreateAsync();
            await using var browser = await LaunchBrowserAsync(playwright);

            // Each worker owns its own page, so a response is always read by the page that asked for it.
            var pageCount = Math.Min(_settings.ParallelPages, Math.Max(1, pendingGroups.Count));

            // Stops the workers when the caller stops reading (cancelled import, too many failed groups).
            using var workersCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var workers = Enumerable.Range(0, pageCount)
                .Select(_ => ScrapeWithOwnPageAsync(browser, pendingGroups, sortedWeeks, results.Writer, workersCancellation.Token))
                .ToList();
            var allWorkers = Task.WhenAll(workers);

            _ = allWorkers.ContinueWith(
                finished => results.Writer.TryComplete(finished.Exception?.GetBaseException()),
                TaskScheduler.Default);

            try
            {
                await foreach (var retrieval in results.Reader.ReadAllAsync(cancellationToken))
                {
                    yield return retrieval;
                }
            }
            finally
            {
                workersCancellation.Cancel();
                await Task.WhenAny(allWorkers);
            }
        }

        private async Task ScrapeWithOwnPageAsync(
            IBrowser browser,
            ConcurrentQueue<string> pendingGroups,
            IReadOnlyList<int> sortedWeeks,
            ChannelWriter<WeekRetrieval> results,
            CancellationToken cancellationToken)
        {
            var hyperplanningPage = await OpenReadyPageAsync(browser, cancellationToken);

            while (pendingGroups.TryDequeue(out var groupName))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var retrievals = await RetrieveGroupAsync(hyperplanningPage, groupName, sortedWeeks, cancellationToken);

                retrievals = await _failedWeekRetrier.RetryAsync(retrievals, IsRetryable, async weeksToRetry =>
                {
                    hyperplanningPage = await RenewPageAsync(browser, hyperplanningPage, cancellationToken);

                    return await RetrieveGroupAsync(hyperplanningPage, groupName, weeksToRetry, cancellationToken);
                });

                if (retrievals.All(retrieval => !retrieval.IsSuccessful))
                {
                    hyperplanningPage = await RenewPageAsync(browser, hyperplanningPage, cancellationToken);
                }

                foreach (var retrieval in retrievals)
                {
                    await results.WriteAsync(retrieval, cancellationToken);
                }
            }
        }

        private Task<IBrowser> LaunchBrowserAsync(IPlaywright playwright)
        {
            return playwright.Chromium.LaunchAsync(new() { Headless = _settings.Headless });
        }

        private async Task<HyperplanningPage> OpenPageAsync(IBrowser browser)
        {
            var page = await browser.NewPageAsync();
            page.SetDefaultTimeout(_settings.TimeoutMs);

            var hyperplanningPage = new HyperplanningPage(page, _classifier, _settings.TimeoutMs);
            await hyperplanningPage.OpenAsync(_settings.PageUrl);

            return hyperplanningPage;
        }

        private async Task<HyperplanningPage> OpenReadyPageAsync(IBrowser browser, CancellationToken cancellationToken)
        {
            var hyperplanningPage = await OpenPageAsync(browser);
            await hyperplanningPage.OpenGroupListAsync(cancellationToken);

            return hyperplanningPage;
        }

        private async Task<HyperplanningPage> RenewPageAsync(IBrowser browser, HyperplanningPage currentPage, CancellationToken cancellationToken)
        {
            await currentPage.CloseAsync();

            return await OpenReadyPageAsync(browser, cancellationToken);
        }

        private bool IsRetryable(WeekRetrieval retrieval)
        {
            return retrieval.FailureReason != WeekNotInCalendarMessage;
        }

        private async Task<List<WeekRetrieval>> RetrieveGroupAsync(
            HyperplanningPage hyperplanningPage,
            string groupName,
            IReadOnlyList<int> weeks,
            CancellationToken cancellationToken)
        {
            CapturedResponse groupResponse;
            int? displayedWeek;

            try
            {
                await Task.Delay(_settings.DelayBetweenRequestsMs, cancellationToken);

                groupResponse = await hyperplanningPage.SelectGroupAsync(groupName, cancellationToken);

                if (!await hyperplanningPage.IsGroupDisplayedAsync(groupName))
                {
                    return FailedWeeks(groupName, weeks, GroupNotDisplayedMessage);
                }

                displayedWeek = await hyperplanningPage.SelectedWeekAsync();
            }
            catch (Exception exception) when (IsRetrievalFailure(exception))
            {
                return FailedWeeks(groupName, weeks, ReasonOf(exception));
            }

            if (displayedWeek is null)
            {
                return FailedWeeks(groupName, weeks, UnreadableWeekMessage);
            }

            var retrievals = new List<WeekRetrieval>();

            // Weeks not published yet are skipped: their coverage stays unknown instead of being reported as failures.
            var publishedWeeks = await hyperplanningPage.PublishedWeeksAsync(weeks);

            foreach (var week in publishedWeeks)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (week == displayedWeek)
                {
                    retrievals.Add(WeekRetrieval.Succeeded(groupName, week, groupResponse.Body, groupResponse.RequestBody));
                }
                else
                {
                    retrievals.Add(await RetrieveWeekAsync(hyperplanningPage, groupName, week, cancellationToken));
                }
            }

            return retrievals;
        }

        private async Task<WeekRetrieval> RetrieveWeekAsync(
            HyperplanningPage hyperplanningPage,
            string groupName,
            int week,
            CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(_settings.DelayBetweenRequestsMs, cancellationToken);

                if (!await hyperplanningPage.HasWeekAsync(week))
                {
                    return WeekRetrieval.Failed(groupName, week, WeekNotInCalendarMessage);
                }

                var captured = await hyperplanningPage.SelectWeekAsync(groupName, week, cancellationToken);
                var displayedWeek = await hyperplanningPage.SelectedWeekAsync();

                if (displayedWeek != week)
                {
                    return WeekRetrieval.Failed(groupName, week, string.Format(WeekNotDisplayedFormat, displayedWeek));
                }

                return WeekRetrieval.Succeeded(groupName, week, captured.Body, captured.RequestBody);
            }
            catch (Exception exception) when (IsRetrievalFailure(exception))
            {
                return WeekRetrieval.Failed(groupName, week, ReasonOf(exception));
            }
        }

        private List<WeekRetrieval> FailedWeeks(string groupName, IEnumerable<int> weeks, string reason)
        {
            return weeks.Select(week => WeekRetrieval.Failed(groupName, week, reason)).ToList();
        }

        private bool IsRetrievalFailure(Exception exception)
        {
            return exception is System.TimeoutException or PlaywrightException;
        }

        private string ReasonOf(Exception exception)
        {
            return exception.Message.Split(LineSeparator).First().Trim();
        }
    }
}
