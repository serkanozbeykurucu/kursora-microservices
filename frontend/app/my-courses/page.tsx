import Link from "next/link";

import { Pagination } from "@/components/courses/Pagination";
import { Container } from "@/components/layout/Container";
import { EnrolledCourseCard } from "@/components/my-courses/EnrolledCourseCard";
import { buttonVariants } from "@/components/ui/button";
import { getCourseById } from "@/lib/api/catalog";
import { getMyEnrollments } from "@/lib/api/ordering";
import type { CourseDetail } from "@/lib/api/types";
import { cn } from "@/lib/utils";

type MyCoursesPageProps = {
  searchParams: Promise<{ pageNumber?: string }>;
};

export default async function MyCoursesPage({
  searchParams,
}: MyCoursesPageProps) {
  const params = await searchParams;
  const pageNumber = Math.max(1, Number(params.pageNumber ?? "1") || 1);
  const enrollmentsPage = await getMyEnrollments(pageNumber, 12);

  const courses = (
    await Promise.all(
      enrollmentsPage.items.map(async (enrollment) => {
        try {
          return await getCourseById(enrollment.courseId);
        } catch {
          return null;
        }
      }),
    )
  ).filter((course): course is CourseDetail => course !== null);

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          My courses
        </h1>
        <p className="text-muted-foreground">
          Courses you own after a successful purchase.
        </p>
      </div>

      {courses.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-16 text-center">
          <p className="text-muted-foreground">
            You are not enrolled in any courses yet.
          </p>
          <Link
            href="/courses"
            className={cn(
              buttonVariants({ size: "lg" }),
              "btn-press mt-6 h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90",
            )}
          >
            Browse courses
          </Link>
        </div>
      ) : (
        <>
          <ul className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {courses.map((course) => (
              <EnrolledCourseCard key={course.id} course={course} />
            ))}
          </ul>
          <Pagination
            pageNumber={enrollmentsPage.pageNumber}
            totalPages={enrollmentsPage.totalPages}
            hasPreviousPage={enrollmentsPage.hasPreviousPage}
            hasNextPage={enrollmentsPage.hasNextPage}
            buildHref={(nextPage) =>
              nextPage <= 1
                ? "/my-courses"
                : `/my-courses?pageNumber=${nextPage}`
            }
          />
        </>
      )}
    </Container>
  );
}
