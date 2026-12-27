using System.Text.Json;
using BookingService.Configuration;
using BookingService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Rebus.Bus;

namespace BookingService.Infrastructure.BackgroundServices;

public class OutboxProcessorJob(
    IServiceScopeFactory scopeFactory,
    IBus bus,
    IOptions<OutboxSettings> outboxSettings,
    ILogger<OutboxProcessorJob> logger,
    ICurrentDateTimeProvider dateTimeProvider) : BackgroundService
{
    private readonly OutboxSettings _options = outboxSettings.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.Interval);

        do
        {
            try
            {
                await Process(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                logger.LogError(e, "Ошибка обработки Outbox");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task Process(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        var messages = await db.OutboxMessages
            .Where(x => x.ProcessedAt == null)
            .OrderBy(x => x.Id)
            .ThenBy(x => x.CreatedAt)
            .Take(_options.BatchSize)
            .ToListAsync(stoppingToken);

        foreach (var message in messages)
        {
            try
            {
                var type = Type.GetType(message.MessageType);
                var request = JsonSerializer.Deserialize(message.Payload, type!);

                await bus.Publish(request);
                message.Process(dateTimeProvider.UtcNow());
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                logger.LogError(e, "Ошибка при обработке записи id={Id} в Outbox", message.Id);
            }
        }
    }
}