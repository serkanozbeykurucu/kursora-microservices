"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";

import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  createReviewAction,
  updateReviewAction,
} from "@/lib/actions/reviews";
import type { Review } from "@/lib/api/types";
import {
  reviewSchema,
  type ReviewFormValues,
} from "@/lib/validation/review";

type ReviewFormProps = {
  courseId: string;
  existingReview: Review | null;
};

export function ReviewForm({ courseId, existingReview }: ReviewFormProps) {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const isEditing = Boolean(existingReview);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<ReviewFormValues>({
    resolver: zodResolver(reviewSchema),
    defaultValues: {
      rating: existingReview?.rating ?? 5,
      comment: existingReview?.comment ?? "",
    },
  });

  async function onSubmit(values: ReviewFormValues): Promise<void> {
    setFormError(null);
    setSuccessMessage(null);

    const actionResult =
      isEditing && existingReview
        ? await updateReviewAction(courseId, existingReview.id, values)
        : await createReviewAction(courseId, values);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    setSuccessMessage(actionResult.message);
    router.refresh();
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
      <div className="space-y-2">
        <Label htmlFor="rating">Rating</Label>
        <select
          id="rating"
          className="flex h-9 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
          aria-invalid={Boolean(errors.rating)}
          {...register("rating", { valueAsNumber: true })}
        >
          {[5, 4, 3, 2, 1].map((ratingValue) => (
            <option key={ratingValue} value={ratingValue}>
              {ratingValue} / 5
            </option>
          ))}
        </select>
        {errors.rating ? (
          <p className="text-sm text-destructive" role="alert">
            {errors.rating.message}
          </p>
        ) : null}
      </div>

      <div className="space-y-2">
        <Label htmlFor="comment">Comment</Label>
        <Textarea
          id="comment"
          rows={5}
          maxLength={2000}
          aria-invalid={Boolean(errors.comment)}
          {...register("comment")}
        />
        {errors.comment ? (
          <p className="text-sm text-destructive" role="alert">
            {errors.comment.message}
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
        disabled={isSubmitting}
        className="btn-press h-10 rounded-full bg-forest px-5 text-chalk hover:bg-forest/90"
      >
        {isSubmitting
          ? "Saving…"
          : isEditing
            ? "Update review"
            : "Publish review"}
      </Button>
    </form>
  );
}
