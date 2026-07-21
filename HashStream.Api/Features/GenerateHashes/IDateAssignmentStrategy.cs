namespace HashStream.Api.Features.GenerateHashes;

public interface IDateAssignmentStrategy
{
    DateOnly NextDate();
}
