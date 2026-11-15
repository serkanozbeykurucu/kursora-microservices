"use client";

import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";

import { Button } from "@/components/ui/button";
import { addToCartAction } from "@/lib/actions/cart";

type AddToCartButtonProps = {
  courseId: string;
};

export function AddToCartButton({ courseId }: AddToCartButtonProps) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [message, setMessage] = useState<string | null>(null);
  const [isError, setIsError] = useState(false);

  function handleAddToCart(): void {
    setMessage(null);
    setIsError(false);

    startTransition(async () => {
      const actionResult = await addToCartAction(courseId);
      if (!actionResult.ok) {
        setIsError(true);
        setMessage(actionResult.message);
        return;
      }

      router.push("/cart");
      router.refresh();
    });
  }

  return (
    <div className="space-y-2">
      <Button
        type="button"
        size="lg"
        disabled={isPending}
        onClick={handleAddToCart}
        className="btn-press h-11 w-full rounded-full bg-forest text-chalk hover:bg-forest/90"
      >
        {isPending ? "Adding…" : "Add to cart"}
      </Button>
      {message ? (
        <p
          className={
            isError ? "text-sm text-destructive" : "text-sm text-forest"
          }
          role={isError ? "alert" : "status"}
        >
          {message}
        </p>
      ) : null}
    </div>
  );
}
