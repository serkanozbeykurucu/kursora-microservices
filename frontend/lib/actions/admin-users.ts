"use server";

import { revalidatePath } from "next/cache";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import { deleteUser, updateUser } from "@/lib/api/identity";
import {
  adminUserSchema,
  type AdminUserFormValues,
} from "@/lib/validation/admin-user";

export type ActionResult =
  | { ok: true; message?: string }
  | { ok: false; message: string };

export async function updateUserAction(
  userId: string,
  values: AdminUserFormValues,
): Promise<ActionResult> {
  const parsed = adminUserSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid user.",
    };
  }

  try {
    await updateUser(userId, parsed.data);
    revalidatePath("/admin/users");
    return { ok: true, message: "User updated." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function deleteUserAction(userId: string): Promise<ActionResult> {
  try {
    await deleteUser(userId);
    revalidatePath("/admin/users");
    return { ok: true, message: "User deleted." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
