using System.Diagnostics;

namespace HashStream.IntegrationTests;

internal static class Poll
{
    private static readonly TimeSpan _interval = TimeSpan.FromMilliseconds(100);

    public static async Task UntilAsync(Func<Task<bool>> condition, TimeSpan timeout, string description)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!await condition())
        {
            if (stopwatch.Elapsed > timeout)
            {
                throw new TimeoutException($"Condition not met within {timeout}: {description}");
            }

            await Task.Delay(_interval);
        }
    }
}
