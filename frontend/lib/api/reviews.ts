import "server-only";

import { ApiError } from "@/lib/api/errors";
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

export async function getMyReview(courseId: string): Promise<Review | null> {
  try {
    return await gatewayFetch<Review>(
      `/reviews/api/v1/reviews/mine?courseId=${encodeURIComponent(courseId)}`,
      {
        cache: "no-store",
      },
    );
  } catch (error) {
    if (error instanceof ApiError && error.responseCode === 404) {
      return null;
    }

    throw error;
  }
}

export async function createReview(input: {
  courseId: string;
  rating: number;
  comment: string;
}): Promise<Review> {
  return gatewayFetch<Review>("/reviews/api/v1/reviews", {
    method: "POST",
    body: input,
    cache: "no-store",
  });
}

export async function updateReview(
  reviewId: string,
  input: { rating: number; comment: string },
): Promise<Review> {
  return gatewayFetch<Review>(
    `/reviews/api/v1/reviews/${encodeURIComponent(reviewId)}`,
    {
      method: "PUT",
      body: input,
      cache: "no-store",
    },
  );
}

export async function deleteReview(reviewId: string): Promise<void> {
  await gatewayFetch<unknown>(
    `/reviews/api/v1/reviews/${encodeURIComponent(reviewId)}`,
    {
      method: "DELETE",
      cache: "no-store",
    },
  );
}
