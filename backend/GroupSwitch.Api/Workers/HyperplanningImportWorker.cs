using GroupSwitch.Api.Hubs;
using GroupSwitch.Business.Scraping.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace GroupSwitch.Api.Workers
{
    public class HyperplanningImportWorker : BackgroundService
    {
        private const string UnexpectedFailureReason = "The import stopped because of an unexpected error.";

        private readonly IImportQueueService _importQueueService;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<HyperplanningImportWorker> _logger;
        private readonly IHubContext<NotificationsHub> _hubContext;

        public HyperplanningImportWorker(IImportQueueService importQueueService, IServiceScopeFactory scopeFactory,ILogger<HyperplanningImportWorker> logger, IHubContext<NotificationsHub> hubContext)
        {
            _hubContext = hubContext;
            _importQueueService = importQueueService;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await RecoverInterruptedImportsAsync();

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var queuedImport = await _importQueueService.DequeueAsync(stoppingToken);
                    await RunImportAsync(queuedImport.ImportRunId, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task RecoverInterruptedImportsAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var importService = scope.ServiceProvider.GetRequiredService<IHyperplanningImportService>();
                var recovered = await importService.RecoverInterruptedAsync();

                if (recovered > 0)
                {
                    _logger.LogWarning("{Count} interrupted Hyperplanning import(s) were marked as interrupted.", recovered);
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not recover interrupted Hyperplanning imports.");
            }
        }

        private async Task RunImportAsync(int importRunId, CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var importService = scope.ServiceProvider.GetRequiredService<IHyperplanningImportService>();

            try
            {
                await importService.RunAsync(importRunId, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(exception, "Hyperplanning import {ImportRunId} failed.", importRunId);
                await importService.FailIfStillRunningAsync(importRunId, UnexpectedFailureReason);
            }

            await NotifyImportFinishedAsync();
        }

        // The import runs outside any HTTP request: tell the open screens that schedules and import logs changed.
        private async Task NotifyImportFinishedAsync()
        {
            try
            {
                await _hubContext.Clients.All.SendAsync(NotificationsHub.DataChangedEvent, "Hyperplanning");
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Could not broadcast the end of a Hyperplanning import.");
            }
        }
    }
}
