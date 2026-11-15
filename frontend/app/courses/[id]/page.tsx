import { notFound } from "next/navigation";

import { CourseHeader } from "@/components/course-detail/CourseHeader";
import { Curriculum } from "@/components/course-detail/Curriculum";
import { RatingSummaryPanel } from "@/components/course-detail/RatingSummaryPanel";
import { ReviewList } from "@/components/course-detail/ReviewList";
import { Container } from "@/components/layout/Container";
import { getCourseById } from "@/lib/api/catalog";
import { ApiError } from "@/lib/api/errors";
import { checkEnrollment } from "@/lib/api/ordering";
import { getCourseReviews, getRatingSummary } from "@/lib/api/reviews";
import { getAccessToken } from "@/lib/auth/session";

type CourseDetailPageProps = {
  params: Promise<{ id: string }>;
};

export default async function CourseDetailPage({
  params,
}: CourseDetailPageProps) {
  const { id } = await params;
  const accessToken = await getAccessToken();
  const isSignedIn = Boolean(accessToken);

  let course;
  try {
    course = await getCourseById(id);
  } catch (error) {
    if (error instanceof ApiError && error.responseCode === 404) {
      notFound();
    }

    throw error;
  }

  const [ratingSummary, reviewsPage, enrollmentCheck] = await Promise.all([
    getRatingSummary(id).catch(() => ({
      average: course.averageRating,
      count: course.ratingCount,
      distribution: {},
    })),
    getCourseReviews(id).catch(() => null),
    isSignedIn
      ? checkEnrollment(id).catch(() => ({ courseId: id, isEnrolled: false }))
      : Promise.resolve({ courseId: id, isEnrolled: false }),
  ]);

  return (
    <Container className="space-y-14 py-12 sm:py-16">
      <CourseHeader
        course={course}
        isSignedIn={isSignedIn}
        isEnrolled={enrollmentCheck.isEnrolled}
      />

      <section className="space-y-4">
        <h2 className="font-display text-3xl font-semibold tracking-tight text-ink">
          About this course
        </h2>
        <p className="max-w-3xl whitespace-pre-line text-base leading-relaxed text-muted-foreground">
          {course.description}
        </p>
      </section>

      <section className="space-y-4">
        <h2 className="font-display text-3xl font-semibold tracking-tight text-ink">
          Curriculum
        </h2>
        <div className="rounded-2xl border border-border bg-card px-4 sm:px-5">
          <Curriculum sections={course.sections} />
        </div>
      </section>

      <section className="space-y-6">
        <h2 className="font-display text-3xl font-semibold tracking-tight text-ink">
          Ratings and reviews
        </h2>
        <RatingSummaryPanel summary={ratingSummary} />
        <ReviewList reviews={reviewsPage?.items ?? []} />
      </section>
    </Container>
  );
}
