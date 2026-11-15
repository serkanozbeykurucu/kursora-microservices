import { z } from "zod";

export const lessonSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, "Title is required.")
    .max(200, "Title must be at most 200 characters."),
  durationMinutes: z
    .number({ error: "Duration is required." })
    .int("Duration must be a whole number.")
    .min(0, "Duration must be at least 0.")
    .max(600, "Duration must be at most 600 minutes."),
  order: z
    .number({ error: "Order is required." })
    .int("Order must be a whole number.")
    .min(0, "Order must be at least 0."),
  isPreview: z.boolean(),
  videoUrl: z
    .string()
    .trim()
    .max(500, "Video URL must be at most 500 characters.")
    .optional()
    .or(z.literal("")),
});

export type LessonFormValues = z.infer<typeof lessonSchema>;
