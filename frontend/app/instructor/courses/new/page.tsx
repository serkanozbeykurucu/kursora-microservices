import Link from "next/link";

import { CourseForm } from "@/components/instructor/CourseForm";
import { Container } from "@/components/layout/Container";
import { getCategories } from "@/lib/api/catalog";

export default async function NewCoursePage() {
  const categories = await getCategories();

  return (
    <Container className="space-y-8 py-12 sm:py-16">
      <div className="space-y-2">
        <Link
          href="/instructor"
          className="text-sm font-medium text-muted-foreground transition-colors hover:text-ink"
        >
          ← Back to instructor
        </Link>
        <h1 className="font-display text-4xl font-semibold tracking-tight text-ink sm:text-5xl">
          New course
        </h1>
        <p className="text-muted-foreground">
          Create a draft, then add sections and lessons before publishing.
        </p>
      </div>

      {categories.length === 0 ? (
        <p className="text-sm text-destructive" role="alert">
          No categories are available. Ask an admin to create one first.
        </p>
      ) : (
        <div className="max-w-2xl rounded-2xl border border-border/70 bg-card/50 p-6 sm:p-8">
          <CourseForm categories={categories} />
        </div>
      )}
    </Container>
  );
}
