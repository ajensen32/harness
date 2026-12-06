using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.WatchReviews;

public sealed class WatchReviewsQueryHandler(ImproverActivity activity)
    : IQueryHandler<WatchReviewsQuery, IAsyncEnumerable<ReviewPulse[]>>
{
    public ValueTask<IAsyncEnumerable<ReviewPulse[]>> Handle(WatchReviewsQuery request, CancellationToken ct) =>
        ValueTask.FromResult(activity.WatchAsync(ct));
}
