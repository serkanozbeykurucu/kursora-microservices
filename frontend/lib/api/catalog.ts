import "server-only";

import { gatewayFetch } from "@/lib/api/gateway";
import type {
  Category,
  CourseDetail,
  CourseSearchParams,
  CourseSummary,
  Paginated,
} from "@/lib/api/types";

function toSearchQuery(params: CourseSearchParams): string {
  const query = new URLSearchParams();

  if (params.search) {
    query.set("search", params.search);
  }
  if (params.categoryId) {
    query.set("categoryId", params.categoryId);
  }
  if (params.level) {
    query.set("level", params.level);
  }
  if (params.minPrice !== undefined) {
    query.set("minPrice", String(params.minPrice));
  }
  if (params.maxPrice !== undefined) {
    query.set("maxPrice", String(params.maxPrice));
  }
  if (params.minRating !== undefined) {
    query.set("minRating", String(params.minRating));
  }
  if (params.sort) {
    query.set("sort", params.sort);
  }
  if (params.pageNumber !== undefined) {
    query.set("pageNumber", String(params.pageNumber));
  }
  if (params.pageSize !== undefined) {
    query.set("pageSize", String(params.pageSize));
  }

  const serialized = query.toString();
  return serialized.length > 0 ? `?${serialized}` : "";
}

export async function getCategories(): Promise<Category[]> {
  const page = await gatewayFetch<Paginated<Category>>(
    "/catalog/api/v1/categories?pageNumber=1&pageSize=100",
    {
      auth: false,
      next: { revalidate: 60 },
    },
  );

  return page.items;
}

export async function searchCourses(
  params: CourseSearchParams = {},
): Promise<Paginated<CourseSummary>> {
  const query = toSearchQuery(params);
  return gatewayFetch<Paginated<CourseSummary>>(
    `/catalog/api/v1/courses${query}`,
    {
      auth: false,
      next: { revalidate: 30 },
    },
  );
}

export async function getCourseById(courseId: string): Promise<CourseDetail> {
  return gatewayFetch<CourseDetail>(`/catalog/api/v1/courses/${courseId}`, {
    auth: false,
    next: { revalidate: 60 },
  });
}
