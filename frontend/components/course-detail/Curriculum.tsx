import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import type { Section } from "@/lib/api/types";
import { formatDurationMinutes } from "@/lib/format";

type CurriculumProps = {
  sections: Section[];
};

export function Curriculum({ sections }: CurriculumProps) {
  if (sections.length === 0) {
    return (
      <p className="text-sm text-muted-foreground">
        Curriculum is not available for this course yet.
      </p>
    );
  }

  const orderedSections = [...sections].sort(
    (left, right) => left.order - right.order,
  );

  return (
    <Accordion>
      {orderedSections.map((section) => {
        const orderedLessons = [...section.lessons].sort(
          (left, right) => left.order - right.order,
        );
        const sectionMinutes = orderedLessons.reduce(
          (sum, lesson) => sum + lesson.durationMinutes,
          0,
        );

        return (
          <AccordionItem key={section.id} value={section.id}>
            <AccordionTrigger className="text-left">
              <span className="flex w-full items-baseline justify-between gap-4 pr-2">
                <span className="font-medium text-ink">{section.title}</span>
                <span className="shrink-0 text-xs font-normal text-muted-foreground">
                  {orderedLessons.length} lessons ·{" "}
                  {formatDurationMinutes(sectionMinutes)}
                </span>
              </span>
            </AccordionTrigger>
            <AccordionContent>
              <ul className="space-y-2 pb-2">
                {orderedLessons.map((lesson) => (
                  <li
                    key={lesson.id}
                    className="flex items-center justify-between gap-3 text-sm"
                  >
                    <span className="text-foreground">
                      {lesson.title}
                      {lesson.isPreview ? (
                        <span className="ml-2 text-xs text-primary">
                          Preview
                        </span>
                      ) : null}
                    </span>
                    <span className="text-muted-foreground">
                      {formatDurationMinutes(lesson.durationMinutes)}
                    </span>
                  </li>
                ))}
              </ul>
            </AccordionContent>
          </AccordionItem>
        );
      })}
    </Accordion>
  );
}
