import Link from "next/link";

import { CourseCard } from "@/components/courses/CourseCard";
import { Container } from "@/components/layout/Container";
import type { CourseSummary } from "@/lib/api/types";

type CourseRailProps = {
  title: string;
  courses: CourseSummary[];
  viewAllHref: string;
};

export function CourseRail({ title, courses, viewAllHref }: CourseRailProps) {
  return (
    <section className="py-14 sm:py-16">
      <Container>
        <div className="mb-8 flex items-end justify-between gap-4">
          <h2 className="font-display text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
            {title}
          </h2>
          <Link
            href={viewAllHref}
            className="text-sm font-medium text-forest underline-offset-4 hover:underline"
          >
            View all
          </Link>
        </div>

        {courses.length === 0 ? (
          <p className="text-sm text-muted-foreground">
            No courses to show yet.
          </p>
        ) : (
          <ul className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {courses.map((course) => (
              <CourseCard key={course.id} course={course} />
            ))}
          </ul>
        )}
      </Container>
    </section>
  );
}
