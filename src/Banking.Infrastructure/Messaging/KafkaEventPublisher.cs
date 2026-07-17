using System.Text.Json;
using Banking.Application.Common.Interfaces;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;

namespace Banking.Infrastructure.Messaging;

public class KafkaSettings
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = "localhost:29092";
}

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(KafkaSettings settings, ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;
        var config = new ProducerConfig
        {
            BootstrapServers = settings.BootstrapServers,
            Acks = Acks.All
        };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishAsync<T>(string topic, string key, T @event, CancellationToken cancellationToken = default)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = JsonSerializer.Serialize(@event, JsonOptions)
        };

        try
        {
            var result = await _producer.ProduceAsync(topic, message, cancellationToken);
            _logger.LogInformation(
                "Published {EventType} to {Topic} (partition {Partition}, offset {Offset})",
                typeof(T).Name, topic, result.Partition.Value, result.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            // The demo treats integration events as fire-and-forget: a Kafka outage
            // must not roll back an already-committed bank transfer.
            _logger.LogError(ex, "Failed to publish {EventType} to {Topic}", typeof(T).Name, topic);
        }
    }

    public void Dispose() => _producer.Dispose();
}
