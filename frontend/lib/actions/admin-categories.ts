"use server";

import { revalidatePath } from "next/cache";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import {
  createCategory,
  deleteCategory,
  updateCategory,
} from "@/lib/api/catalog";
import {
  categorySchema,
  type CategoryFormValues,
} from "@/lib/validation/category";

export type ActionResult =
  | { ok: true; message?: string }
  | { ok: false; message: string };

function revalidateCategoryViews(): void {
  revalidatePath("/admin/categories");
  revalidatePath("/courses");
  revalidatePath("/");
}

export async function createCategoryAction(
  values: CategoryFormValues,
): Promise<ActionResult> {
  const parsed = categorySchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid category.",
    };
  }

  try {
    await createCategory(parsed.data);
    revalidateCategoryViews();
    return { ok: true, message: "Category created." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function updateCategoryAction(
  categoryId: string,
  values: CategoryFormValues,
): Promise<ActionResult> {
  const parsed = categorySchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid category.",
    };
  }

  try {
    await updateCategory(categoryId, parsed.data);
    revalidateCategoryViews();
    return { ok: true, message: "Category updated." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function deleteCategoryAction(
  categoryId: string,
): Promise<ActionResult> {
  try {
    await deleteCategory(categoryId);
    revalidateCategoryViews();
    return { ok: true, message: "Category deleted." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
