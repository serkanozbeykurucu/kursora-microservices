import type { RatingSummary } from "@/lib/api/types";
import { formatRating } from "@/lib/format";

type RatingSummaryPanelProps = {
  summary: RatingSummary;
};

export function RatingSummaryPanel({ summary }: RatingSummaryPanelProps) {
  const stars = [5, 4, 3, 2, 1];

  return (
    <div className="grid gap-8 rounded-2xl border border-border bg-card p-6 sm:grid-cols-[9rem_minmax(0,1fr)] sm:items-center">
      <div>
        <p className="font-display text-5xl font-semibold text-ink">
          {formatRating(summary.average)}
        </p>
        <p className="mt-1 text-sm text-muted-foreground">
          {summary.count} reviews
        </p>
      </div>

      <ul className="space-y-2.5">
        {stars.map((star) => {
          const count = summary.distribution[String(star)] ?? 0;
          const percent =
            summary.count > 0 ? Math.round((count / summary.count) * 100) : 0;

          return (
            <li
              key={star}
              className="grid grid-cols-[2rem_1fr_2.5rem] items-center gap-2 text-sm"
            >
              <span className="text-muted-foreground">{star}</span>
              <div className="h-2.5 overflow-hidden rounded-full bg-secondary">
                <div
                  className="h-full rounded-full bg-mark"
                  style={{ width: `${percent}%` }}
                />
              </div>
              <span className="text-right text-muted-foreground">{count}</span>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
