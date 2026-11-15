"use client";

import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";

import { Button } from "@/components/ui/button";
import { clearCartAction } from "@/lib/actions/cart";

export function ClearCartButton() {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  function handleClear(): void {
    setErrorMessage(null);
    startTransition(async () => {
      const actionResult = await clearCartAction();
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
        onClick={handleClear}
      >
        {isPending ? "Clearing…" : "Clear cart"}
      </Button>
      {errorMessage ? (
        <p className="text-xs text-destructive" role="alert">
          {errorMessage}
        </p>
      ) : null}
    </div>
  );
}
