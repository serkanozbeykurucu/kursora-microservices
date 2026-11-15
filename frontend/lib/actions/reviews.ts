"use server";

import { revalidatePath } from "next/cache";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import { createReview, updateReview } from "@/lib/api/reviews";
import { reviewSchema, type ReviewFormValues } from "@/lib/validation/review";

export type ReviewActionResult =
  | { ok: true; message: string }
  | { ok: false; message: string };

export async function createReviewAction(
  courseId: string,
  values: ReviewFormValues,
): Promise<ReviewActionResult> {
  const parsed = reviewSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid review.",
    };
  }

  try {
    await createReview({
      courseId,
      rating: parsed.data.rating,
      comment: parsed.data.comment,
    });
    revalidatePath(`/my-courses/${courseId}`);
    revalidatePath(`/courses/${courseId}`);
    return { ok: true, message: "Review published." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function updateReviewAction(
  courseId: string,
  reviewId: string,
  values: ReviewFormValues,
): Promise<ReviewActionResult> {
  const parsed = reviewSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid review.",
    };
  }

  try {
    await updateReview(reviewId, {
      rating: parsed.data.rating,
      comment: parsed.data.comment,
    });
    revalidatePath(`/my-courses/${courseId}`);
    revalidatePath(`/courses/${courseId}`);
    return { ok: true, message: "Review updated." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
