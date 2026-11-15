"use client";

import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";

import { Button } from "@/components/ui/button";
import { markNotificationReadAction } from "@/lib/actions/notifications";

type MarkAsReadButtonProps = {
  notificationId: string;
};

export function MarkAsReadButton({ notificationId }: MarkAsReadButtonProps) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  function handleMarkAsRead(): void {
    setErrorMessage(null);
    startTransition(async () => {
      const actionResult = await markNotificationReadAction(notificationId);
      if (!actionResult.ok) {
        setErrorMessage(actionResult.message);
        return;
      }

      router.refresh();
    });
  }

  return (
    <div className="space-y-1">
      <Button
        type="button"
        variant="outline"
        size="sm"
        disabled={isPending}
        onClick={handleMarkAsRead}
      >
        {isPending ? "Updating…" : "Mark as read"}
      </Button>
      {errorMessage ? (
        <p className="text-xs text-destructive" role="alert">
          {errorMessage}
        </p>
      ) : null}
    </div>
  );
}
