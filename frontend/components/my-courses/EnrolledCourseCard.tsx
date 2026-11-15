import Link from "next/link";

import { CourseThumbnail } from "@/components/courses/CourseThumbnail";
import { buttonVariants } from "@/components/ui/button";
import type { CourseDetail } from "@/lib/api/types";
import { cn } from "@/lib/utils";

type EnrolledCourseCardProps = {
  course: CourseDetail;
};

export function EnrolledCourseCard({ course }: EnrolledCourseCardProps) {
  return (
    <li className="overflow-hidden rounded-2xl border border-border bg-card">
      <CourseThumbnail
        title={course.title}
        thumbnailUrl={course.thumbnailUrl}
        className="relative aspect-[16/9] overflow-hidden"
      />
      <div className="space-y-3 p-5">
        <div className="space-y-1">
          <p className="text-sm text-muted-foreground">{course.categoryName}</p>
          <h2 className="font-display text-xl font-semibold text-ink">
            {course.title}
          </h2>
          <p className="line-clamp-2 text-sm text-muted-foreground">
            {course.shortDescription}
          </p>
        </div>
        <Link
          href={`/my-courses/${course.id}`}
          className={cn(
            buttonVariants({ size: "sm" }),
            "btn-press h-9 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90",
          )}
        >
          Continue learning
        </Link>
      </div>
    </li>
  );
}
