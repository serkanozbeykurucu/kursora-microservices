"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  createCourseAction,
  updateCourseAction,
} from "@/lib/actions/instructor-courses";
import type { Category, CourseDetail } from "@/lib/api/types";
import { CourseLevelValue } from "@/lib/api/types";
import {
  courseSchema,
  type CourseFormValues,
} from "@/lib/validation/course";

type CourseFormProps = {
  categories: Category[];
  course?: CourseDetail;
};

const LEVEL_OPTIONS = [
  { label: "Beginner", value: CourseLevelValue.Beginner },
  { label: "Intermediate", value: CourseLevelValue.Intermediate },
  { label: "Advanced", value: CourseLevelValue.Advanced },
] as const;

function levelNameToValue(levelName: string): number {
  if (levelName === "Intermediate") {
    return CourseLevelValue.Intermediate;
  }
  if (levelName === "Advanced") {
    return CourseLevelValue.Advanced;
  }
  return CourseLevelValue.Beginner;
}

export function CourseForm({ categories, course }: CourseFormProps) {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const isEditing = Boolean(course);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<CourseFormValues>({
    resolver: zodResolver(courseSchema),
    defaultValues: {
      title: course?.title ?? "",
      shortDescription: course?.shortDescription ?? "",
      description: course?.description ?? "",
      price: course?.price ?? 0,
      level: course ? levelNameToValue(course.level) : CourseLevelValue.Beginner,
      categoryId: course?.categoryId ?? categories[0]?.id ?? "",
      thumbnailUrl: course?.thumbnailUrl ?? "",
    },
  });

  async function onSubmit(values: CourseFormValues): Promise<void> {
    setFormError(null);
    setSuccessMessage(null);

    const actionResult = isEditing && course
      ? await updateCourseAction(course.id, values)
      : await createCourseAction(values);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    if (!isEditing && actionResult.courseId) {
      router.push(`/instructor/courses/${actionResult.courseId}/edit`);
      router.refresh();
      return;
    }

    setSuccessMessage(actionResult.message ?? "Saved.");
    router.refresh();
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-5">
      <div className="space-y-2">
        <Label htmlFor="title">Title</Label>
        <Input
          id="title"
          aria-invalid={Boolean(errors.title)}
          {...register("title")}
        />
        {errors.title ? (
          <p className="text-sm text-destructive">{errors.title.message}</p>
        ) : null}
      </div>

      <div className="space-y-2">
        <Label htmlFor="shortDescription">Short description</Label>
        <Textarea
          id="shortDescription"
          rows={3}
          aria-invalid={Boolean(errors.shortDescription)}
          {...register("shortDescription")}
        />
        {errors.shortDescription ? (
          <p className="text-sm text-destructive">
            {errors.shortDescription.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-2">
        <Label htmlFor="description">Description</Label>
        <Textarea
          id="description"
          rows={8}
          aria-invalid={Boolean(errors.description)}
          {...register("description")}
        />
        {errors.description ? (
          <p className="text-sm text-destructive">
            {errors.description.message}
          </p>
        ) : null}
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <div className="space-y-2">
          <Label htmlFor="price">Price</Label>
          <Input
            id="price"
            type="number"
            min={0}
            step="0.01"
            aria-invalid={Boolean(errors.price)}
            {...register("price", { valueAsNumber: true })}
          />
          {errors.price ? (
            <p className="text-sm text-destructive">{errors.price.message}</p>
          ) : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor="level">Level</Label>
          <select
            id="level"
            className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
            aria-invalid={Boolean(errors.level)}
            {...register("level", { valueAsNumber: true })}
          >
            {LEVEL_OPTIONS.map((levelOption) => (
              <option key={levelOption.value} value={levelOption.value}>
                {levelOption.label}
              </option>
            ))}
          </select>
          {errors.level ? (
            <p className="text-sm text-destructive">{errors.level.message}</p>
          ) : null}
        </div>
      </div>

      <div className="space-y-2">
        <Label htmlFor="categoryId">Category</Label>
        <select
          id="categoryId"
          className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
          aria-invalid={Boolean(errors.categoryId)}
          {...register("categoryId")}
        >
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
        {errors.categoryId ? (
          <p className="text-sm text-destructive">
            {errors.categoryId.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-2">
        <Label htmlFor="thumbnailUrl">Thumbnail URL (optional)</Label>
        <Input
          id="thumbnailUrl"
          aria-invalid={Boolean(errors.thumbnailUrl)}
          {...register("thumbnailUrl")}
        />
        {errors.thumbnailUrl ? (
          <p className="text-sm text-destructive">
            {errors.thumbnailUrl.message}
          </p>
        ) : null}
      </div>

      {formError ? (
        <p className="text-sm text-destructive" role="alert">
          {formError}
        </p>
      ) : null}
      {successMessage ? (
        <p className="text-sm text-forest" role="status">
          {successMessage}
        </p>
      ) : null}

      <Button
        type="submit"
        disabled={isSubmitting || categories.length === 0}
        className="btn-press h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90"
      >
        {isSubmitting
          ? isEditing
            ? "Saving…"
            : "Creating…"
          : isEditing
            ? "Save details"
            : "Create draft"}
      </Button>
    </form>
  );
}
