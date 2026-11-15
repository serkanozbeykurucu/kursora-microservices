import Link from "next/link";

import { CourseStatusBadge } from "@/components/instructor/CourseStatusBadge";
import { buttonVariants } from "@/components/ui/button";
import type { CourseSummary } from "@/lib/api/types";
import { formatPricePln } from "@/lib/format";
import { cn } from "@/lib/utils";

type InstructorCourseRowProps = {
  course: CourseSummary;
};

export function InstructorCourseRow({ course }: InstructorCourseRowProps) {
  return (
    <li className="flex flex-col gap-4 border-b border-border/60 py-5 last:border-b-0 sm:flex-row sm:items-center sm:justify-between">
      <div className="min-w-0 space-y-2">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="truncate font-display text-xl font-semibold text-ink">
            {course.title}
          </h2>
          <CourseStatusBadge status={course.status} />
        </div>
        <p className="line-clamp-2 text-sm text-muted-foreground">
          {course.shortDescription}
        </p>
        <p className="text-sm text-muted-foreground">
          {course.categoryName} · {course.level} · {formatPricePln(course.price)}
        </p>
      </div>
      <Link
        href={`/instructor/courses/${course.id}/edit`}
        className={cn(
          buttonVariants({ size: "sm" }),
          "btn-press h-9 shrink-0 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90",
        )}
      >
        Edit
      </Link>
    </li>
  );
}
