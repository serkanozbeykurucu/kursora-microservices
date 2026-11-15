"use client";

import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";

import { Button } from "@/components/ui/button";
import { removeFromCartAction } from "@/lib/actions/cart";

type RemoveCartItemButtonProps = {
  courseId: string;
};

export function RemoveCartItemButton({ courseId }: RemoveCartItemButtonProps) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  function handleRemove(): void {
    setErrorMessage(null);
    startTransition(async () => {
      const actionResult = await removeFromCartAction(courseId);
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
        variant="ghost"
        size="sm"
        disabled={isPending}
        onClick={handleRemove}
        className="text-muted-foreground hover:text-destructive"
      >
        {isPending ? "Removing…" : "Remove"}
      </Button>
      {errorMessage ? (
        <p className="text-xs text-destructive" role="alert">
          {errorMessage}
        </p>
      ) : null}
    </div>
  );
}
