import { z } from "zod";

import { CourseLevelValue } from "@/lib/api/types";

export const courseSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, "Title is required.")
    .max(200, "Title must be at most 200 characters."),
  shortDescription: z
    .string()
    .trim()
    .min(1, "Short description is required.")
    .max(500, "Short description must be at most 500 characters."),
  description: z
    .string()
    .trim()
    .min(1, "Description is required.")
    .max(10000, "Description must be at most 10000 characters."),
  price: z
    .number({ error: "Price is required." })
    .min(0, "Price must be at least 0.")
    .max(10000, "Price must be at most 10000."),
  level: z
    .number({ error: "Level is required." })
    .int("Level must be a whole number.")
    .min(CourseLevelValue.Beginner, "Select a valid level.")
    .max(CourseLevelValue.Advanced, "Select a valid level."),
  categoryId: z.string().uuid("Select a category."),
  thumbnailUrl: z
    .string()
    .trim()
    .max(500, "Thumbnail URL must be at most 500 characters.")
    .optional()
    .or(z.literal("")),
});

export type CourseFormValues = z.infer<typeof courseSchema>;
