import Link from "next/link";

import { CourseThumbnail } from "@/components/courses/CourseThumbnail";
import type { CourseSummary } from "@/lib/api/types";
import { formatPricePln, formatRating } from "@/lib/format";

type CourseCardProps = {
  course: CourseSummary;
};

export function CourseCard({ course }: CourseCardProps) {
  return (
    <li>
      <Link
        href={`/courses/${course.id}`}
        className="lift-card group block overflow-hidden rounded-2xl border border-border/80 bg-card"
      >
        <CourseThumbnail
          title={course.title}
          thumbnailUrl={course.thumbnailUrl}
          className="relative aspect-[16/10] overflow-hidden"
        />
        <div className="space-y-3 p-4 sm:p-5">
          <div className="flex items-start justify-between gap-3">
            <h3 className="font-display text-lg font-semibold leading-snug text-ink transition-colors group-hover:text-forest sm:text-xl">
              {course.title}
            </h3>
            <span className="shrink-0 rounded-full bg-secondary px-2.5 py-1 text-xs font-medium text-ink">
              {course.level}
            </span>
          </div>
          <p className="line-clamp-2 text-sm leading-relaxed text-muted-foreground">
            {course.shortDescription}
          </p>
          <div className="flex items-center justify-between gap-3 pt-1 text-sm">
            <span className="truncate text-muted-foreground">
              {course.instructorName}
            </span>
            <span className="font-medium text-ink">
              {formatPricePln(course.price)}
            </span>
          </div>
          <p className="text-xs text-muted-foreground">
            <span className="font-medium text-star">
              {formatRating(course.averageRating)}
            </span>
            {" from "}
            {course.ratingCount} reviews
          </p>
        </div>
      </Link>
    </li>
  );
}
