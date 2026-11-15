import "server-only";

import { gatewayFetch } from "@/lib/api/gateway";
import type { AppNotification, Paginated, UnreadCount } from "@/lib/api/types";

export async function getMyNotifications(
  pageNumber = 1,
  pageSize = 20,
): Promise<Paginated<AppNotification>> {
  const query = new URLSearchParams({
    pageNumber: String(pageNumber),
    pageSize: String(pageSize),
  });

  return gatewayFetch<Paginated<AppNotification>>(
    `/notifications/api/v1/notifications/mine?${query.toString()}`,
    {
      cache: "no-store",
    },
  );
}

export async function getUnreadNotificationCount(): Promise<UnreadCount> {
  return gatewayFetch<UnreadCount>(
    "/notifications/api/v1/notifications/mine/unread-count",
    {
      cache: "no-store",
    },
  );
}

export async function markNotificationAsRead(
  notificationId: string,
): Promise<void> {
  await gatewayFetch<unknown>(
    `/notifications/api/v1/notifications/${encodeURIComponent(notificationId)}/mark-as-read`,
    {
      method: "POST",
      cache: "no-store",
    },
  );
}
