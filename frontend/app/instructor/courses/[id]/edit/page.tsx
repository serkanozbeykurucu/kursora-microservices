import Link from "next/link";
import { notFound } from "next/navigation";

import { CourseForm } from "@/components/instructor/CourseForm";
import { CourseStatusBadge } from "@/components/instructor/CourseStatusBadge";
import { CurriculumEditor } from "@/components/instructor/CurriculumEditor";
import { PublishButton } from "@/components/instructor/PublishButton";
import { Container } from "@/components/layout/Container";
import { ApiError } from "@/lib/api/errors";
import { getCategories, getManagedCourseById } from "@/lib/api/catalog";

type EditCoursePageProps = {
  params: Promise<{ id: string }>;
};

export default async function EditCoursePage({ params }: EditCoursePageProps) {
  const { id: courseId } = await params;

  let course;
  try {
    course = await getManagedCourseById(courseId);
  } catch (error) {
    if (error instanceof ApiError && error.responseCode === 404) {
      notFound();
    }
    throw error;
  }

  const categories = await getCategories();

  return (
    <Container className="space-y-10 py-12 sm:py-16">
      <div className="space-y-3">
        <Link
          href="/instructor"
          className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
        >
          ← Back to instructor
        </Link>
        <div className="flex flex-wrap items-center gap-3">
          <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
            Edit course
          </h1>
          <CourseStatusBadge status={course.status} />
        </div>
        <p className="text-muted-foreground">{course.title}</p>
      </div>

      <section className="space-y-4">
        <h2 className="font-display text-2xl font-semibold text-ink">
          Details
        </h2>
        <div className="max-w-2xl rounded-2xl border border-border/70 bg-card/50 p-6 sm:p-8">
          <CourseForm categories={categories} course={course} />
        </div>
      </section>

      <CurriculumEditor courseId={course.id} sections={course.sections} />

      <section className="space-y-3 rounded-2xl border border-border/70 bg-card/50 p-6">
        <h2 className="font-display text-2xl font-semibold text-ink">
          Publish
        </h2>
        <p className="text-sm text-muted-foreground">
          Publishing makes the course visible in search. Backend validation
          errors are shown below.
        </p>
        <PublishButton courseId={course.id} status={course.status} />
      </section>
    </Container>
  );
}
