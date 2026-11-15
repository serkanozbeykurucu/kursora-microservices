import { z } from "zod";

export const sectionSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, "Title is required.")
    .max(200, "Title must be at most 200 characters."),
  order: z
    .number({ error: "Order is required." })
    .int("Order must be a whole number.")
    .min(0, "Order must be at least 0."),
});

export type SectionFormValues = z.infer<typeof sectionSchema>;
