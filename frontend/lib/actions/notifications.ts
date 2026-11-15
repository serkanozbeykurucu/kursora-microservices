"use server";

import { revalidatePath } from "next/cache";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import { markNotificationAsRead } from "@/lib/api/notifications";

export type NotificationActionResult =
  | { ok: true }
  | { ok: false; message: string };

export async function markNotificationReadAction(
  notificationId: string,
): Promise<NotificationActionResult> {
  try {
    await markNotificationAsRead(notificationId);
    revalidatePath("/", "layout");
    revalidatePath("/notifications");
    return { ok: true };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
