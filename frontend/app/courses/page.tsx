import { Suspense } from "react";

import { CourseFilters } from "@/components/courses/CourseFilters";
import { CourseList } from "@/components/courses/CourseList";
import { Pagination } from "@/components/courses/Pagination";
import { Container } from "@/components/layout/Container";
import { getCategories, searchCourses } from "@/lib/api/catalog";
import type { CourseSearchParams } from "@/lib/api/types";

type CoursesPageProps = {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
};

function readParam(
  value: string | string[] | undefined,
): string | undefined {
  if (Array.isArray(value)) {
    return value[0];
  }

  return value;
}

function toSearchParams(
  raw: Record<string, string | string[] | undefined>,
): CourseSearchParams {
  const pageNumber = Number(readParam(raw.pageNumber) ?? "1");
  const pageSize = Number(readParam(raw.pageSize) ?? "12");
  const minPriceRaw = readParam(raw.minPrice);
  const maxPriceRaw = readParam(raw.maxPrice);
  const minRatingRaw = readParam(raw.minRating);

  return {
    search: readParam(raw.search),
    categoryId: readParam(raw.categoryId),
    level: readParam(raw.level),
    minPrice: minPriceRaw ? Number(minPriceRaw) : undefined,
    maxPrice: maxPriceRaw ? Number(maxPriceRaw) : undefined,
    minRating: minRatingRaw ? Number(minRatingRaw) : undefined,
    sort: readParam(raw.sort) ?? "Newest",
    pageNumber: Number.isFinite(pageNumber) && pageNumber > 0 ? pageNumber : 1,
    pageSize:
      Number.isFinite(pageSize) && pageSize > 0
        ? Math.min(pageSize, 100)
        : 12,
  };
}

function buildPageHref(
  current: CourseSearchParams,
  pageNumber: number,
): string {
  const params = new URLSearchParams();

  if (current.search) {
    params.set("search", current.search);
  }
  if (current.categoryId) {
    params.set("categoryId", current.categoryId);
  }
  if (current.level) {
    params.set("level", current.level);
  }
  if (current.minPrice !== undefined) {
    params.set("minPrice", String(current.minPrice));
  }
  if (current.maxPrice !== undefined) {
    params.set("maxPrice", String(current.maxPrice));
  }
  if (current.minRating !== undefined) {
    params.set("minRating", String(current.minRating));
  }
  if (current.sort && current.sort !== "Newest") {
    params.set("sort", current.sort);
  }
  if (pageNumber > 1) {
    params.set("pageNumber", String(pageNumber));
  }

  const query = params.toString();
  return query ? `/courses?${query}` : "/courses";
}

export default async function CoursesPage({ searchParams }: CoursesPageProps) {
  const rawParams = await searchParams;
  const filters = toSearchParams(rawParams);

  const [categories, coursesPage] = await Promise.all([
    getCategories().catch(() => []),
    searchCourses(filters).catch(() => null),
  ]);

  return (
    <Container className="py-12 sm:py-16">
      <div className="mb-10 space-y-3">
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          Courses
        </h1>
        <p className="max-w-xl text-muted-foreground">
          Search, filter, and sort the catalog.
        </p>
      </div>

      <div className="grid gap-8 lg:grid-cols-[17rem_minmax(0,1fr)]">
        <aside className="lg:sticky lg:top-24 lg:self-start">
          <Suspense
            fallback={
              <div className="h-96 animate-pulse rounded-2xl bg-card" />
            }
          >
            <CourseFilters categories={categories} />
          </Suspense>
        </aside>

        <div>
          {coursesPage ? (
            <>
              <p className="mb-4 text-sm text-muted-foreground">
                {coursesPage.totalCount} courses
              </p>
              <CourseList courses={coursesPage.items} />
              <Pagination
                pageNumber={coursesPage.pageNumber}
                totalPages={coursesPage.totalPages}
                hasPreviousPage={coursesPage.hasPreviousPage}
                hasNextPage={coursesPage.hasNextPage}
                buildHref={(pageNumber) => buildPageHref(filters, pageNumber)}
              />
            </>
          ) : (
            <p className="border-y border-border/80 py-10 text-sm text-muted-foreground">
              The catalog is temporarily unavailable. Try again shortly.
            </p>
          )}
        </div>
      </div>
    </Container>
  );
}
