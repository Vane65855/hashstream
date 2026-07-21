using HashStream.Contracts;

namespace HashStream.Messaging;

public interface IHashPublisher
{
    Task<int> PublishBatchAsync(IReadOnlyList<HashGeneratedV1> batch, CancellationToken cancellationToken);
}
