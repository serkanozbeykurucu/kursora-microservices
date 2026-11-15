"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  createLessonAction,
  deleteLessonAction,
  updateLessonAction,
} from "@/lib/actions/instructor-courses";
import type { Lesson } from "@/lib/api/types";
import {
  lessonSchema,
  type LessonFormValues,
} from "@/lib/validation/lesson";

type LessonEditorProps = {
  courseId: string;
  sectionId: string;
  lesson?: Lesson;
  defaultOrder: number;
  onCancelEdit?: () => void;
};

export function LessonEditor({
  courseId,
  sectionId,
  lesson,
  defaultOrder,
  onCancelEdit,
}: LessonEditorProps) {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const isEditing = Boolean(lesson);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<LessonFormValues>({
    resolver: zodResolver(lessonSchema),
    defaultValues: {
      title: lesson?.title ?? "",
      durationMinutes: lesson?.durationMinutes ?? 10,
      order: lesson?.order ?? defaultOrder,
      isPreview: lesson?.isPreview ?? false,
      videoUrl: lesson?.videoUrl ?? "",
    },
  });

  async function onSubmit(values: LessonFormValues): Promise<void> {
    setFormError(null);

    const actionResult =
      isEditing && lesson
        ? await updateLessonAction(courseId, sectionId, lesson.id, values)
        : await createLessonAction(courseId, sectionId, values);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    if (!isEditing) {
      reset({
        title: "",
        durationMinutes: 10,
        order: defaultOrder + 1,
        isPreview: false,
        videoUrl: "",
      });
    } else if (onCancelEdit) {
      onCancelEdit();
    }

    router.refresh();
  }

  async function handleDelete(): Promise<void> {
    if (!lesson) {
      return;
    }

    const confirmed = window.confirm(`Delete lesson "${lesson.title}"?`);
    if (!confirmed) {
      return;
    }

    setIsDeleting(true);
    setFormError(null);
    const actionResult = await deleteLessonAction(
      courseId,
      sectionId,
      lesson.id,
    );
    setIsDeleting(false);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    router.refresh();
  }

  return (
    <form
      onSubmit={handleSubmit(onSubmit)}
      className="space-y-3 rounded-xl border border-border/60 bg-background/70 p-4"
    >
      <div className="grid gap-3 sm:grid-cols-2">
        <div className="space-y-2 sm:col-span-2">
          <Label htmlFor={`lesson-title-${lesson?.id ?? "new"}`}>
            Lesson title
          </Label>
          <Input
            id={`lesson-title-${lesson?.id ?? "new"}`}
            aria-invalid={Boolean(errors.title)}
            {...register("title")}
          />
          {errors.title ? (
            <p className="text-sm text-destructive">{errors.title.message}</p>
          ) : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor={`lesson-duration-${lesson?.id ?? "new"}`}>
            Duration (minutes)
          </Label>
          <Input
            id={`lesson-duration-${lesson?.id ?? "new"}`}
            type="number"
            min={0}
            max={600}
            aria-invalid={Boolean(errors.durationMinutes)}
            {...register("durationMinutes", { valueAsNumber: true })}
          />
          {errors.durationMinutes ? (
            <p className="text-sm text-destructive">
              {errors.durationMinutes.message}
            </p>
          ) : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor={`lesson-order-${lesson?.id ?? "new"}`}>Order</Label>
          <Input
            id={`lesson-order-${lesson?.id ?? "new"}`}
            type="number"
            min={0}
            aria-invalid={Boolean(errors.order)}
            {...register("order", { valueAsNumber: true })}
          />
          {errors.order ? (
            <p className="text-sm text-destructive">{errors.order.message}</p>
          ) : null}
        </div>
      </div>

      <div className="space-y-2">
        <Label htmlFor={`lesson-video-${lesson?.id ?? "new"}`}>
          Video URL (optional)
        </Label>
        <Input
          id={`lesson-video-${lesson?.id ?? "new"}`}
          aria-invalid={Boolean(errors.videoUrl)}
          {...register("videoUrl")}
        />
        {errors.videoUrl ? (
          <p className="text-sm text-destructive">{errors.videoUrl.message}</p>
        ) : null}
      </div>

      <label className="flex items-center gap-2 text-sm text-ink">
        <input type="checkbox" className="size-4" {...register("isPreview")} />
        Preview lesson
      </label>

      {formError ? (
        <p className="text-sm text-destructive" role="alert">
          {formError}
        </p>
      ) : null}

      <div className="flex flex-wrap gap-2">
        <Button
          type="submit"
          disabled={isSubmitting || isDeleting}
          className="btn-press h-9 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90"
        >
          {isSubmitting
            ? "Saving…"
            : isEditing
              ? "Save lesson"
              : "Add lesson"}
        </Button>
        {isEditing ? (
          <>
            {onCancelEdit ? (
              <Button
                type="button"
                variant="outline"
                disabled={isSubmitting || isDeleting}
                onClick={onCancelEdit}
                className="h-9 rounded-full"
              >
                Cancel
              </Button>
            ) : null}
            <Button
              type="button"
              variant="outline"
              disabled={isSubmitting || isDeleting}
              onClick={handleDelete}
              className="h-9 rounded-full text-destructive"
            >
              {isDeleting ? "Deleting…" : "Delete"}
            </Button>
          </>
        ) : null}
      </div>
    </form>
  );
}
