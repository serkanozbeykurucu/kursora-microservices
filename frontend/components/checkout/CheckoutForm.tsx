"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { checkoutAction } from "@/lib/actions/checkout";

const checkoutCardSchema = z.object({
  cardNumber: z
    .string()
    .trim()
    .min(1, "Card number is required.")
    .regex(/^\d{13,19}$/, "Card number must be 13 to 19 digits."),
});

type CheckoutCardValues = z.infer<typeof checkoutCardSchema>;

function createIdempotencyKey(): string {
  return crypto.randomUUID();
}

export function CheckoutForm() {
  const [formError, setFormError] = useState<string | null>(null);
  const [idempotencyKey, setIdempotencyKey] = useState(createIdempotencyKey);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<CheckoutCardValues>({
    resolver: zodResolver(checkoutCardSchema),
    defaultValues: {
      cardNumber: "",
    },
  });

  async function onSubmit(values: CheckoutCardValues): Promise<void> {
    setFormError(null);

    const actionResult = await checkoutAction({
      cardNumber: values.cardNumber,
      idempotencyKey,
    });

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      setIdempotencyKey(createIdempotencyKey());
    }
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-5">
      <div className="space-y-2">
        <Label htmlFor="cardNumber">Card number</Label>
        <Input
          id="cardNumber"
          inputMode="numeric"
          autoComplete="cc-number"
          placeholder="4111111111111111"
          aria-invalid={Boolean(errors.cardNumber)}
          {...register("cardNumber")}
        />
        {errors.cardNumber ? (
          <p className="text-sm text-destructive" role="alert">
            {errors.cardNumber.message}
          </p>
        ) : (
          <p className="text-sm text-muted-foreground">
            Mock payment. Use any 13–19 digit card; ending in 0000 fails.
          </p>
        )}
      </div>

      {formError ? (
        <p className="text-sm text-destructive" role="alert">
          {formError}
        </p>
      ) : null}

      <Button
        type="submit"
        size="lg"
        disabled={isSubmitting}
        className="btn-press h-11 w-full rounded-full bg-forest text-chalk hover:bg-forest/90"
      >
        {isSubmitting ? "Processing…" : "Pay now"}
      </Button>
    </form>
  );
}
