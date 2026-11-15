import Link from "next/link";

import { AddToCartButton } from "@/components/course-detail/AddToCartButton";
import { CourseThumbnail } from "@/components/courses/CourseThumbnail";
import { buttonVariants } from "@/components/ui/button";
import type { CourseDetail } from "@/lib/api/types";
import { formatPricePln, formatRating } from "@/lib/format";
import { cn } from "@/lib/utils";

type CourseHeaderProps = {
  course: CourseDetail;
  isSignedIn: boolean;
  isEnrolled: boolean;
};

export function CourseHeader({
  course,
  isSignedIn,
  isEnrolled,
}: CourseHeaderProps) {
  return (
    <div className="grid gap-8 lg:grid-cols-[minmax(0,1.35fr)_minmax(0,0.75fr)] lg:items-start">
      <div className="space-y-5">
        <p className="text-sm font-medium text-forest">
          {course.categoryName}
          <span className="mx-2 text-border">/</span>
          {course.level}
        </p>
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl lg:text-6xl">
          <span className="mark-underline">{course.title}</span>
        </h1>
        <p className="max-w-2xl text-lg leading-relaxed text-muted-foreground">
          {course.shortDescription}
        </p>
        <p className="text-sm text-muted-foreground">
          Taught by {course.instructorName}
          <span className="mx-2 text-border">/</span>
          <span className="font-medium text-star">
            {formatRating(course.averageRating)}
          </span>
          {" from "}
          {course.ratingCount} reviews
          <span className="mx-2 text-border">/</span>
          {course.enrollmentCount} students
        </p>
      </div>

      <aside className="overflow-hidden rounded-2xl border border-border bg-card shadow-[0_18px_40px_-28px_rgba(18,20,18,0.45)]">
        <CourseThumbnail
          title={course.title}
          thumbnailUrl={course.thumbnailUrl}
          priority
          className="relative aspect-video overflow-hidden"
        />
        <div className="space-y-4 p-5">
          <p className="font-display text-3xl font-semibold text-ink">
            {formatPricePln(course.price)}
          </p>
          {!isSignedIn ? (
            <Link
              href={`/login?returnUrl=${encodeURIComponent(`/courses/${course.id}`)}`}
              className={cn(
                buttonVariants({ size: "lg" }),
                "btn-press h-11 w-full rounded-full bg-forest text-chalk hover:bg-forest/90",
              )}
            >
              Sign in to enroll
            </Link>
          ) : null}
          {isSignedIn && isEnrolled ? (
            <Link
              href={`/my-courses/${course.id}`}
              className={cn(
                buttonVariants({ size: "lg" }),
                "btn-press h-11 w-full rounded-full bg-forest text-chalk hover:bg-forest/90",
              )}
            >
              Go to course
            </Link>
          ) : null}
          {isSignedIn && !isEnrolled ? (
            <AddToCartButton courseId={course.id} />
          ) : null}
        </div>
      </aside>
    </div>
  );
}
