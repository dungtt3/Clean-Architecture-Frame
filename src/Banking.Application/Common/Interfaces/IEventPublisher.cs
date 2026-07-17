namespace Banking.Application.Common.Interfaces;

/// <summary>Publishes application-level integration events to Kafka.</summary>
public interface IEventPublisher
{
    Task PublishAsync<T>(string topic, string key, T @event, CancellationToken cancellationToken = default);
}
