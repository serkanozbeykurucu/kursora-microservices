import Link from "next/link";
import { notFound, redirect } from "next/navigation";

import { Curriculum } from "@/components/course-detail/Curriculum";
import { Container } from "@/components/layout/Container";
import { ReviewForm } from "@/components/reviews/ReviewForm";
import { getCourseById } from "@/lib/api/catalog";
import { ApiError } from "@/lib/api/errors";
import { checkEnrollment } from "@/lib/api/ordering";
import { getMyReview } from "@/lib/api/reviews";

type MyCourseDetailPageProps = {
  params: Promise<{ id: string }>;
};

export default async function MyCourseDetailPage({
  params,
}: MyCourseDetailPageProps) {
  const { id } = await params;

  const enrollmentCheck = await checkEnrollment(id);
  if (!enrollmentCheck.isEnrolled) {
    redirect(`/courses/${id}`);
  }

  let course;
  try {
    course = await getCourseById(id);
  } catch (error) {
    if (error instanceof ApiError && error.responseCode === 404) {
      notFound();
    }

    throw error;
  }

  const existingReview = await getMyReview(id);

  return (
    <Container className="space-y-12 py-12 sm:py-16">
      <div className="space-y-3">
        <Link
          href="/my-courses"
          className="text-sm text-forest underline-offset-4 hover:underline"
        >
          Back to my courses
        </Link>
        <p className="text-sm font-medium text-forest">
          {course.categoryName}
          <span className="mx-2 text-border">/</span>
          {course.level}
        </p>
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          {course.title}
        </h1>
        <p className="max-w-2xl text-muted-foreground">
          {course.shortDescription}
        </p>
      </div>

      <section className="space-y-4">
        <h2 className="font-display text-3xl font-semibold tracking-tight text-ink">
          Curriculum
        </h2>
        <div className="rounded-2xl border border-border bg-card px-4 sm:px-5">
          <Curriculum sections={course.sections} />
        </div>
      </section>

      <section className="max-w-2xl space-y-4">
        <h2 className="font-display text-3xl font-semibold tracking-tight text-ink">
          {existingReview ? "Edit your review" : "Write a review"}
        </h2>
        <p className="text-sm text-muted-foreground">
          Share how this course went for you. Your rating updates the public
          course page.
        </p>
        <div className="rounded-2xl border border-border bg-card p-6">
          <ReviewForm courseId={id} existingReview={existingReview} />
        </div>
      </section>
    </Container>
  );
}
