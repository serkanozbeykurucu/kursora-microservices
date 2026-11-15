import { z } from "zod";

export const reviewSchema = z.object({
  rating: z
    .number()
    .int("Rating must be a whole number.")
    .min(1, "Rating must be between 1 and 5.")
    .max(5, "Rating must be between 1 and 5."),
  comment: z
    .string()
    .trim()
    .min(1, "Comment is required.")
    .max(2000, "Comment must be at most 2000 characters."),
});

export type ReviewFormValues = z.infer<typeof reviewSchema>;
