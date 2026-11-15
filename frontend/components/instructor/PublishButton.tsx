"use client";

import { useRouter } from "next/navigation";
import { useState, useTransition } from "react";

import { Button } from "@/components/ui/button";
import { publishCourseAction } from "@/lib/actions/instructor-courses";

type PublishButtonProps = {
  courseId: string;
  status: string;
};

export function PublishButton({ courseId, status }: PublishButtonProps) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const isDraft = status === "Draft";

  function handlePublish(): void {
    setErrorMessage(null);
    setSuccessMessage(null);
    startTransition(async () => {
      const actionResult = await publishCourseAction(courseId);
      if (!actionResult.ok) {
        setErrorMessage(actionResult.message);
        return;
      }

      setSuccessMessage(actionResult.message ?? "Course published.");
      router.refresh();
    });
  }

  if (!isDraft) {
    return (
      <p className="text-sm text-muted-foreground">
        This course is {status.toLowerCase()} and cannot be published again.
      </p>
    );
  }

  return (
    <div className="space-y-2">
      <Button
        type="button"
        disabled={isPending}
        onClick={handlePublish}
        className="btn-press h-11 rounded-full bg-forest px-6 text-chalk hover:bg-forest/90"
      >
        {isPending ? "Publishing…" : "Publish course"}
      </Button>
      {errorMessage ? (
        <p className="text-sm text-destructive" role="alert">
          {errorMessage}
        </p>
      ) : null}
      {successMessage ? (
        <p className="text-sm text-forest" role="status">
          {successMessage}
        </p>
      ) : null}
    </div>
  );
}
