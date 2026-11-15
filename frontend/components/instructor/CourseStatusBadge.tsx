import { cn } from "@/lib/utils";

type CourseStatusBadgeProps = {
  status: string;
};

export function CourseStatusBadge({ status }: CourseStatusBadgeProps) {
  const isDraft = status === "Draft";
  const isPublished = status === "Published";
  const isArchived = status === "Archived";

  return (
    <span
      className={cn(
        "inline-flex rounded-full px-2.5 py-0.5 text-xs font-medium",
        isDraft && "bg-muted text-muted-foreground",
        isPublished && "bg-forest/10 text-forest",
        isArchived && "bg-star/20 text-ink",
        !isDraft && !isPublished && !isArchived && "bg-muted text-muted-foreground",
      )}
    >
      {status}
    </span>
  );
}
