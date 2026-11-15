import { z } from "zod";

export const adminUserSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(1, "Full name is required.")
    .max(200, "Full name must be at most 200 characters."),
  role: z.enum(["Student", "Instructor", "Admin"], {
    error: "Select a valid role.",
  }),
});

export type AdminUserFormValues = z.infer<typeof adminUserSchema>;
