import "server-only";

import { gatewayFetch } from "@/lib/api/gateway";
import type { Paginated, RatingSummary, Review } from "@/lib/api/types";

export async function getRatingSummary(
  courseId: string,
): Promise<RatingSummary> {
  return gatewayFetch<RatingSummary>(
    `/reviews/api/v1/reviews/summary?courseId=${encodeURIComponent(courseId)}`,
    {
      auth: false,
      next: { revalidate: 30 },
    },
  );
}

export async function getCourseReviews(
  courseId: string,
  sort = "Newest",
  pageNumber = 1,
  pageSize = 10,
): Promise<Paginated<Review>> {
  const query = new URLSearchParams({
    courseId,
    sort,
    pageNumber: String(pageNumber),
    pageSize: String(pageSize),
  });

  return gatewayFetch<Paginated<Review>>(
    `/reviews/api/v1/reviews?${query.toString()}`,
    {
      auth: false,
      next: { revalidate: 30 },
    },
  );
}
