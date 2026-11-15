import { SectionEditor } from "@/components/instructor/SectionEditor";
import type { Section } from "@/lib/api/types";

type CurriculumEditorProps = {
  courseId: string;
  sections: Section[];
};

export function CurriculumEditor({
  courseId,
  sections,
}: CurriculumEditorProps) {
  const sortedSections = [...sections].sort(
    (leftSection, rightSection) => leftSection.order - rightSection.order,
  );
  const nextOrder =
    sortedSections.length > 0
      ? Math.max(...sortedSections.map((section) => section.order)) + 1
      : 0;

  return (
    <div className="space-y-6">
      <div className="space-y-2">
        <h2 className="font-display text-2xl font-semibold text-ink">
          Curriculum
        </h2>
        <p className="text-sm text-muted-foreground">
          Publish requires at least one section, and every section needs at
          least one lesson.
        </p>
      </div>

      {sortedSections.map((section) => (
        <SectionEditor
          key={section.id}
          courseId={courseId}
          section={section}
          defaultOrder={section.order}
        />
      ))}

      <SectionEditor courseId={courseId} defaultOrder={nextOrder} />
    </div>
  );
}
