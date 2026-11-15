import { z } from "zod";

export const checkoutSchema = z.object({
  cardNumber: z
    .string()
    .trim()
    .min(1, "Card number is required.")
    .regex(/^\d{13,19}$/, "Card number must be 13 to 19 digits."),
  idempotencyKey: z.string().uuid("Idempotency key is required."),
});

export type CheckoutFormValues = z.infer<typeof checkoutSchema>;
