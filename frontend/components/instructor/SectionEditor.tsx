"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { LessonEditor } from "@/components/instructor/LessonEditor";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  createSectionAction,
  deleteSectionAction,
  updateSectionAction,
} from "@/lib/actions/instructor-courses";
import type { Section } from "@/lib/api/types";
import {
  sectionSchema,
  type SectionFormValues,
} from "@/lib/validation/section";

type SectionEditorProps = {
  courseId: string;
  section?: Section;
  defaultOrder: number;
};

export function SectionEditor({
  courseId,
  section,
  defaultOrder,
}: SectionEditorProps) {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [editingLessonId, setEditingLessonId] = useState<string | null>(null);
  const isEditing = Boolean(section);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<SectionFormValues>({
    resolver: zodResolver(sectionSchema),
    defaultValues: {
      title: section?.title ?? "",
      order: section?.order ?? defaultOrder,
    },
  });

  async function onSubmit(values: SectionFormValues): Promise<void> {
    setFormError(null);

    const actionResult =
      isEditing && section
        ? await updateSectionAction(courseId, section.id, values)
        : await createSectionAction(courseId, values);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    if (!isEditing) {
      reset({
        title: "",
        order: defaultOrder + 1,
      });
    }

    router.refresh();
  }

  async function handleDelete(): Promise<void> {
    if (!section) {
      return;
    }

    const confirmed = window.confirm(`Delete section "${section.title}"?`);
    if (!confirmed) {
      return;
    }

    setIsDeleting(true);
    setFormError(null);
    const actionResult = await deleteSectionAction(courseId, section.id);
    setIsDeleting(false);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    router.refresh();
  }

  const sortedLessons = section
    ? [...section.lessons].sort(
        (leftLesson, rightLesson) => leftLesson.order - rightLesson.order,
      )
    : [];

  return (
    <div className="space-y-4 rounded-2xl border border-border/70 bg-card/50 p-5">
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-3">
        <div className="grid gap-3 sm:grid-cols-[1fr_8rem_auto]">
          <div className="space-y-2">
            <Label htmlFor={`section-title-${section?.id ?? "new"}`}>
              Section title
            </Label>
            <Input
              id={`section-title-${section?.id ?? "new"}`}
              aria-invalid={Boolean(errors.title)}
              {...register("title")}
            />
            {errors.title ? (
              <p className="text-sm text-destructive">{errors.title.message}</p>
            ) : null}
          </div>
          <div className="space-y-2">
            <Label htmlFor={`section-order-${section?.id ?? "new"}`}>
              Order
            </Label>
            <Input
              id={`section-order-${section?.id ?? "new"}`}
              type="number"
              min={0}
              aria-invalid={Boolean(errors.order)}
              {...register("order", { valueAsNumber: true })}
            />
            {errors.order ? (
              <p className="text-sm text-destructive">{errors.order.message}</p>
            ) : null}
          </div>
          <div className="flex items-end gap-2">
            <Button
              type="submit"
              disabled={isSubmitting || isDeleting}
              className="btn-press h-8 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90"
            >
              {isSubmitting
                ? "Saving…"
                : isEditing
                  ? "Save"
                  : "Add section"}
            </Button>
            {isEditing ? (
              <Button
                type="button"
                variant="outline"
                disabled={isSubmitting || isDeleting}
                onClick={handleDelete}
                className="h-8 rounded-full text-destructive"
              >
                {isDeleting ? "…" : "Delete"}
              </Button>
            ) : null}
          </div>
        </div>
        {formError ? (
          <p className="text-sm text-destructive" role="alert">
            {formError}
          </p>
        ) : null}
      </form>

      {section ? (
        <div className="space-y-3 border-t border-border/60 pt-4">
          <h3 className="text-sm font-medium text-ink">Lessons</h3>
          {sortedLessons.length === 0 ? (
            <p className="text-sm text-muted-foreground">
              No lessons yet. Add at least one before publishing.
            </p>
          ) : (
            <ul className="space-y-3">
              {sortedLessons.map((lesson) => (
                <li key={lesson.id}>
                  {editingLessonId === lesson.id ? (
                    <LessonEditor
                      courseId={courseId}
                      sectionId={section.id}
                      lesson={lesson}
                      defaultOrder={lesson.order}
                      onCancelEdit={() => setEditingLessonId(null)}
                    />
                  ) : (
                    <div className="flex flex-col gap-2 rounded-xl border border-border/50 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
                      <div>
                        <p className="font-medium text-ink">{lesson.title}</p>
                        <p className="text-xs text-muted-foreground">
                          Order {lesson.order} · {lesson.durationMinutes} min
                          {lesson.isPreview ? " · Preview" : ""}
                        </p>
                      </div>
                      <Button
                        type="button"
                        variant="outline"
                        className="h-8 rounded-full"
                        onClick={() => setEditingLessonId(lesson.id)}
                      >
                        Edit
                      </Button>
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}
          <LessonEditor
            courseId={courseId}
            sectionId={section.id}
            defaultOrder={
              sortedLessons.length > 0
                ? Math.max(...sortedLessons.map((lesson) => lesson.order)) + 1
                : 0
            }
          />
        </div>
      ) : null}
    </div>
  );
}
