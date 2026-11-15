"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import { checkoutWithEnvelope } from "@/lib/api/ordering";
import {
  checkoutSchema,
  type CheckoutFormValues,
} from "@/lib/validation/checkout";

export type CheckoutActionResult =
  | { ok: true }
  | { ok: false; message: string };

function isNextRedirectError(error: unknown): boolean {
  return (
    typeof error === "object" &&
    error !== null &&
    "digest" in error &&
    typeof (error as { digest?: unknown }).digest === "string" &&
    (error as { digest: string }).digest.startsWith("NEXT_REDIRECT")
  );
}

function revalidateAfterCheckout(): void {
  revalidatePath("/", "layout");
  revalidatePath("/cart");
  revalidatePath("/orders");
  revalidatePath("/my-courses");
  revalidatePath("/notifications");
}

export async function checkoutAction(
  values: CheckoutFormValues,
): Promise<CheckoutActionResult> {
  const parsed = checkoutSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid checkout data.",
    };
  }

  try {
    const checkoutResult = await checkoutWithEnvelope(
      parsed.data.cardNumber,
      parsed.data.idempotencyKey,
    );

    revalidateAfterCheckout();

    if (checkoutResult.outcome === "paid") {
      redirect(`/checkout/success?orderId=${checkoutResult.order.id}`);
    }

    redirect(`/checkout/failure?orderId=${checkoutResult.order.id}`);
  } catch (error) {
    if (isNextRedirectError(error)) {
      throw error;
    }

    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
