using GTD.Data;
using GTD.Tasks;
using Microsoft.EntityFrameworkCore;

namespace GTD.Reviews;

/// <param name="Completed">このレビューの対象(前回のレビューより後、今回のレビューまでに完了したもの)。</param>
public record ReviewSummary(Review Review, TaskFilter Completed, int CompletedCount);

/// <summary>
/// レビューの対象は暦の週ではなく前回のレビューを起点に決める。1週飛ばしても漏れない。
/// </summary>
public class ReviewService(IDbContextFactory<GtdDbContext> dbFactory, TimeProvider time)
{
    public async Task<Review?> LastAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Reviews.AsNoTracking().OrderByDescending(r => r.FinishedAt).FirstOrDefaultAsync();
    }

    /// <summary>前回のレビューからの日数。一度も実施していなければ null。</summary>
    public async Task<int?> DaysSinceLastAsync() => await LastAsync() is { } last
        ? time.Today().DayNumber - time.LocalDate(last.FinishedAt).DayNumber
        : null;

    /// <summary>実施済みのレビューを新しい順に返す。</summary>
    public async Task<List<ReviewSummary>> ListAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var reviews = await db.Reviews.AsNoTracking().OrderBy(r => r.FinishedAt).ToListAsync();
        var summaries = new List<ReviewSummary>();
        DateTime? previous = null;
        foreach (var review in reviews)
        {
            var filter = TaskFilter.Completed(previous, review.FinishedAt);
            summaries.Add(new ReviewSummary(review, filter, await filter.Apply(db.Tasks, time.Today()).CountAsync()));
            previous = review.FinishedAt;
        }

        summaries.Reverse();
        return summaries;
    }

    public async Task<int> FinishAsync(string? memo)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var review = new Review(memo, time.UtcDateTime());
        db.Reviews.Add(review);
        await db.SaveChangesAsync();
        return review.Id;
    }
}
