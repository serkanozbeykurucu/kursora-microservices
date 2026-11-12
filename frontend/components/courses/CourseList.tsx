import { CourseCard } from "@/components/courses/CourseCard";
import type { CourseSummary } from "@/lib/api/types";

type CourseListProps = {
  courses: CourseSummary[];
};

export function CourseList({ courses }: CourseListProps) {
  if (courses.length === 0) {
    return (
      <div className="rounded-2xl border border-dashed border-border bg-card/60 px-6 py-14 text-center">
        <p className="font-display text-xl font-semibold text-ink">
          No courses match
        </p>
        <p className="mt-2 text-sm text-muted-foreground">
          Clear filters or try a broader search.
        </p>
      </div>
    );
  }

  return (
    <ul className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
      {courses.map((course) => (
        <CourseCard key={course.id} course={course} />
      ))}
    </ul>
  );
}
