"use server";

import { revalidatePath } from "next/cache";

import { getDisplayErrorMessage } from "@/lib/api/errors";
import {
  createCourse,
  createLesson,
  createSection,
  deleteLesson,
  deleteSection,
  publishCourse,
  updateCourse,
  updateLesson,
  updateSection,
} from "@/lib/api/catalog";
import type { CourseWriteInput } from "@/lib/api/types";
import { courseSchema, type CourseFormValues } from "@/lib/validation/course";
import {
  lessonSchema,
  type LessonFormValues,
} from "@/lib/validation/lesson";
import {
  sectionSchema,
  type SectionFormValues,
} from "@/lib/validation/section";

export type ActionResult =
  | { ok: true; message?: string; courseId?: string }
  | { ok: false; message: string };

function toCourseWriteInput(values: CourseFormValues): CourseWriteInput {
  const thumbnailUrl = values.thumbnailUrl?.trim();

  return {
    title: values.title,
    shortDescription: values.shortDescription,
    description: values.description,
    price: values.price,
    level: values.level,
    categoryId: values.categoryId,
    thumbnailUrl: thumbnailUrl ? thumbnailUrl : null,
  };
}

function revalidateInstructorCourse(courseId: string): void {
  revalidatePath("/instructor");
  revalidatePath(`/instructor/courses/${courseId}/edit`);
  revalidatePath(`/courses/${courseId}`);
  revalidatePath("/courses");
}

export async function createCourseAction(
  values: CourseFormValues,
): Promise<ActionResult> {
  const parsed = courseSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid course.",
    };
  }

  try {
    const createdCourse = await createCourse(toCourseWriteInput(parsed.data));
    revalidatePath("/instructor");
    return { ok: true, courseId: createdCourse.id, message: "Course created." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function updateCourseAction(
  courseId: string,
  values: CourseFormValues,
): Promise<ActionResult> {
  const parsed = courseSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid course.",
    };
  }

  try {
    await updateCourse(courseId, toCourseWriteInput(parsed.data));
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Course updated." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function publishCourseAction(
  courseId: string,
): Promise<ActionResult> {
  try {
    await publishCourse(courseId);
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Course published." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function createSectionAction(
  courseId: string,
  values: SectionFormValues,
): Promise<ActionResult> {
  const parsed = sectionSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid section.",
    };
  }

  try {
    await createSection(courseId, parsed.data);
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Section added." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function updateSectionAction(
  courseId: string,
  sectionId: string,
  values: SectionFormValues,
): Promise<ActionResult> {
  const parsed = sectionSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid section.",
    };
  }

  try {
    await updateSection(courseId, sectionId, parsed.data);
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Section updated." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function deleteSectionAction(
  courseId: string,
  sectionId: string,
): Promise<ActionResult> {
  try {
    await deleteSection(courseId, sectionId);
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Section deleted." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function createLessonAction(
  courseId: string,
  sectionId: string,
  values: LessonFormValues,
): Promise<ActionResult> {
  const parsed = lessonSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid lesson.",
    };
  }

  try {
    const videoUrl = parsed.data.videoUrl?.trim();
    await createLesson(courseId, sectionId, {
      title: parsed.data.title,
      durationMinutes: parsed.data.durationMinutes,
      order: parsed.data.order,
      isPreview: parsed.data.isPreview,
      videoUrl: videoUrl ? videoUrl : null,
    });
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Lesson added." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function updateLessonAction(
  courseId: string,
  sectionId: string,
  lessonId: string,
  values: LessonFormValues,
): Promise<ActionResult> {
  const parsed = lessonSchema.safeParse(values);
  if (!parsed.success) {
    return {
      ok: false,
      message: parsed.error.issues[0]?.message ?? "Invalid lesson.",
    };
  }

  try {
    const videoUrl = parsed.data.videoUrl?.trim();
    await updateLesson(courseId, sectionId, lessonId, {
      title: parsed.data.title,
      durationMinutes: parsed.data.durationMinutes,
      order: parsed.data.order,
      isPreview: parsed.data.isPreview,
      videoUrl: videoUrl ? videoUrl : null,
    });
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Lesson updated." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}

export async function deleteLessonAction(
  courseId: string,
  sectionId: string,
  lessonId: string,
): Promise<ActionResult> {
  try {
    await deleteLesson(courseId, sectionId, lessonId);
    revalidateInstructorCourse(courseId);
    return { ok: true, message: "Lesson deleted." };
  } catch (error) {
    return { ok: false, message: getDisplayErrorMessage(error) };
  }
}
