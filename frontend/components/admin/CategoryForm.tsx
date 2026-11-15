"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  createCategoryAction,
  deleteCategoryAction,
  updateCategoryAction,
} from "@/lib/actions/admin-categories";
import type { Category } from "@/lib/api/types";
import {
  categorySchema,
  type CategoryFormValues,
} from "@/lib/validation/category";

type CategoryFormProps = {
  category?: Category;
};

export function CategoryForm({ category }: CategoryFormProps) {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const isEditing = Boolean(category);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CategoryFormValues>({
    resolver: zodResolver(categorySchema),
    defaultValues: {
      name: category?.name ?? "",
    },
  });

  async function onSubmit(values: CategoryFormValues): Promise<void> {
    setFormError(null);
    setSuccessMessage(null);

    const actionResult =
      isEditing && category
        ? await updateCategoryAction(category.id, values)
        : await createCategoryAction(values);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    if (!isEditing) {
      reset({ name: "" });
    }

    setSuccessMessage(actionResult.message ?? "Saved.");
    router.refresh();
  }

  async function handleDelete(): Promise<void> {
    if (!category) {
      return;
    }

    const confirmed = window.confirm(`Delete category "${category.name}"?`);
    if (!confirmed) {
      return;
    }

    setIsDeleting(true);
    setFormError(null);
    setSuccessMessage(null);
    const actionResult = await deleteCategoryAction(category.id);
    setIsDeleting(false);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    router.refresh();
  }

  return (
    <div className="space-y-3 border-b border-border/60 py-5 last:border-b-0">
      {isEditing && category ? (
        <p className="text-xs text-muted-foreground">Slug: {category.slug}</p>
      ) : null}

      <form
        onSubmit={handleSubmit(onSubmit)}
        className="grid gap-3 sm:grid-cols-[1fr_auto_auto]"
      >
        <div className="space-y-2">
          <Label htmlFor={`category-name-${category?.id ?? "new"}`}>
            {isEditing ? "Name" : "New category name"}
          </Label>
          <Input
            id={`category-name-${category?.id ?? "new"}`}
            aria-invalid={Boolean(errors.name)}
            {...register("name")}
          />
          {errors.name ? (
            <p className="text-sm text-destructive">{errors.name.message}</p>
          ) : null}
        </div>

        <div className="flex items-end">
          <Button
            type="submit"
            disabled={isSubmitting || isDeleting}
            className="btn-press h-8 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90"
          >
            {isSubmitting
              ? "Saving…"
              : isEditing
                ? "Save"
                : "Create"}
          </Button>
        </div>

        {isEditing ? (
          <div className="flex items-end">
            <Button
              type="button"
              variant="outline"
              disabled={isSubmitting || isDeleting}
              onClick={handleDelete}
              className="h-8 rounded-full text-destructive"
            >
              {isDeleting ? "Deleting…" : "Delete"}
            </Button>
          </div>
        ) : null}
      </form>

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
    </div>
  );
}
