using GroupSwitch.Business.Scraping.Interfaces;

namespace GroupSwitch.Api.Workers
{
    public class HyperplanningImportWorker : BackgroundService
    {
        private const string UnexpectedFailureReason = "The import stopped because of an unexpected error.";

        private readonly IImportQueueService _importQueueService;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<HyperplanningImportWorker> _logger;

        public HyperplanningImportWorker(IImportQueueService importQueueService, IServiceScopeFactory scopeFactory,ILogger<HyperplanningImportWorker> logger)
        {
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
        }
    }
}
