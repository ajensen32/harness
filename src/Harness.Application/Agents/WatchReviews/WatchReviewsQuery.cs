using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.WatchReviews;

public sealed record WatchReviewsQuery : IQuery<IAsyncEnumerable<ReviewPulse[]>>;
