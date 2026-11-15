import Link from "next/link";

import { InstructorCourseRow } from "@/components/instructor/InstructorCourseRow";
import { Pagination } from "@/components/courses/Pagination";
import { Container } from "@/components/layout/Container";
import { buttonVariants } from "@/components/ui/button";
import { getMyCourses } from "@/lib/api/catalog";
import { cn } from "@/lib/utils";

type InstructorPageProps = {
  searchParams: Promise<{ pageNumber?: string }>;
};

export default async function InstructorPage({
  searchParams,
}: InstructorPageProps) {
  const params = await searchParams;
  const pageNumber = Math.max(1, Number(params.pageNumber ?? "1") || 1);
  const coursesPage = await getMyCourses(pageNumber, 20);
  const hasCourses = coursesPage.items.length > 0;

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="space-y-2">
          <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
            Instructor
          </h1>
          <p className="text-muted-foreground">
            Manage your drafts, published courses, and curriculum.
          </p>
        </div>
        <Link
          href="/instructor/courses/new"
          className={cn(
            buttonVariants({ size: "lg" }),
            "btn-press h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
          )}
        >
          New course
        </Link>
      </div>

      {!hasCourses ? (
        <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-16 text-center">
          <p className="text-muted-foreground">
            You have not created any courses yet.
          </p>
          <Link
            href="/instructor/courses/new"
            className={cn(
              buttonVariants({ size: "lg" }),
              "btn-press mt-6 h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
            )}
          >
            Create your first course
          </Link>
        </div>
      ) : (
        <>
          <ul className="rounded-2xl border border-border/70 bg-card/50 px-5 sm:px-6">
            {coursesPage.items.map((course) => (
              <InstructorCourseRow key={course.id} course={course} />
            ))}
          </ul>
          <Pagination
            pageNumber={coursesPage.pageNumber}
            totalPages={coursesPage.totalPages}
            hasPreviousPage={coursesPage.hasPreviousPage}
            hasNextPage={coursesPage.hasNextPage}
            buildHref={(nextPage) =>
              nextPage <= 1
                ? "/instructor"
                : `/instructor?pageNumber=${nextPage}`
            }
          />
        </>
      )}
    </Container>
  );
}
