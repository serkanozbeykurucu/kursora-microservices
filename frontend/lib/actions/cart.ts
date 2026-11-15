"use server";

import { revalidatePath } from "next/cache";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import { addCartItem, clearCart, removeCartItem } from "@/lib/api/ordering";

export type ActionResult =
  | { ok: true; message?: string }
  | { ok: false; message: string };

function revalidateCartViews(courseId?: string): void {
  revalidatePath("/", "layout");
  revalidatePath("/cart");
  if (courseId) {
    revalidatePath(`/courses/${courseId}`);
  }
}

export async function addToCartAction(courseId: string): Promise<ActionResult> {
  try {
    await addCartItem(courseId);
    revalidateCartViews(courseId);
    return { ok: true, message: "Course added to cart." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function removeFromCartAction(
  courseId: string,
): Promise<ActionResult> {
  try {
    await removeCartItem(courseId);
    revalidateCartViews(courseId);
    return { ok: true };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function clearCartAction(): Promise<ActionResult> {
  try {
    await clearCart();
    revalidateCartViews();
    return { ok: true };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
