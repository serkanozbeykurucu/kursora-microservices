import type { Review } from "@/lib/api/types";

type ReviewListProps = {
  reviews: Review[];
};

export function ReviewList({ reviews }: ReviewListProps) {
  if (reviews.length === 0) {
    return (
      <div className="rounded-2xl border border-dashed border-border bg-card/50 px-5 py-8">
        <p className="text-sm text-muted-foreground">
          No reviews yet. Be the first after you enroll.
        </p>
      </div>
    );
  }

  return (
    <ul className="space-y-4">
      {reviews.map((review) => (
        <li
          key={review.id}
          className="rounded-2xl border border-border bg-card p-5"
        >
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <p className="font-display font-semibold text-ink">
              {review.userName}
            </p>
            <p className="text-sm font-medium text-star">{review.rating} / 5</p>
          </div>
          {review.comment ? (
            <p className="mt-3 text-sm leading-relaxed text-muted-foreground">
              {review.comment}
            </p>
          ) : null}
          <p className="mt-3 text-xs text-muted-foreground">
            {new Date(review.createdAt).toLocaleDateString("en-GB", {
              year: "numeric",
              month: "short",
              day: "numeric",
            })}
          </p>
        </li>
      ))}
    </ul>
  );
}
