import "server-only";

import { gatewayFetch } from "@/lib/api/gateway";
import type {
  Category,
  CategoryWriteInput,
  CourseDetail,
  CourseSearchParams,
  CourseSummary,
  CourseWriteInput,
  Lesson,
  LessonWriteInput,
  Paginated,
  Section,
  SectionWriteInput,
} from "@/lib/api/types";

function toSearchQuery(params: CourseSearchParams): string {
  const query = new URLSearchParams();

  if (params.search) {
    query.set("search", params.search);
  }
  if (params.categoryId) {
    query.set("categoryId", params.categoryId);
  }
  if (params.level) {
    query.set("level", params.level);
  }
  if (params.minPrice !== undefined) {
    query.set("minPrice", String(params.minPrice));
  }
  if (params.maxPrice !== undefined) {
    query.set("maxPrice", String(params.maxPrice));
  }
  if (params.minRating !== undefined) {
    query.set("minRating", String(params.minRating));
  }
  if (params.sort) {
    query.set("sort", params.sort);
  }
  if (params.pageNumber !== undefined) {
    query.set("pageNumber", String(params.pageNumber));
  }
  if (params.pageSize !== undefined) {
    query.set("pageSize", String(params.pageSize));
  }

  const serialized = query.toString();
  return serialized.length > 0 ? `?${serialized}` : "";
}

export async function getCategories(): Promise<Category[]> {
  const page = await gatewayFetch<Paginated<Category>>(
    "/catalog/api/v1/categories?pageNumber=1&pageSize=100",
    {
      auth: false,
      next: { revalidate: 60 },
    },
  );

  return page.items;
}

export async function getManagedCategories(): Promise<Category[]> {
  const page = await gatewayFetch<Paginated<Category>>(
    "/catalog/api/v1/categories?pageNumber=1&pageSize=100",
    {
      cache: "no-store",
    },
  );

  return page.items;
}

export async function createCategory(
  input: CategoryWriteInput,
): Promise<Category> {
  return gatewayFetch<Category>("/catalog/api/v1/categories", {
    method: "POST",
    body: input,
    cache: "no-store",
  });
}

export async function updateCategory(
  categoryId: string,
  input: CategoryWriteInput,
): Promise<Category> {
  return gatewayFetch<Category>(
    `/catalog/api/v1/categories/${encodeURIComponent(categoryId)}`,
    {
      method: "PUT",
      body: input,
      cache: "no-store",
    },
  );
}

export async function deleteCategory(categoryId: string): Promise<void> {
  await gatewayFetch<unknown>(
    `/catalog/api/v1/categories/${encodeURIComponent(categoryId)}`,
    {
      method: "DELETE",
      cache: "no-store",
    },
  );
}

export async function searchCourses(
  params: CourseSearchParams = {},
): Promise<Paginated<CourseSummary>> {
  const query = toSearchQuery(params);
  return gatewayFetch<Paginated<CourseSummary>>(
    `/catalog/api/v1/courses${query}`,
    {
      auth: false,
      next: { revalidate: 30 },
    },
  );
}

export async function getMyCourses(
  pageNumber = 1,
  pageSize = 20,
): Promise<Paginated<CourseSummary>> {
  const query = new URLSearchParams({
    pageNumber: String(pageNumber),
    pageSize: String(pageSize),
  });

  return gatewayFetch<Paginated<CourseSummary>>(
    `/catalog/api/v1/courses/mine?${query.toString()}`,
    {
      cache: "no-store",
    },
  );
}

export async function getCourseById(courseId: string): Promise<CourseDetail> {
  return gatewayFetch<CourseDetail>(`/catalog/api/v1/courses/${courseId}`, {
    auth: false,
    next: { revalidate: 60 },
  });
}

export async function getManagedCourseById(
  courseId: string,
): Promise<CourseDetail> {
  return gatewayFetch<CourseDetail>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}`,
    {
      cache: "no-store",
    },
  );
}

export async function createCourse(
  input: CourseWriteInput,
): Promise<CourseDetail> {
  return gatewayFetch<CourseDetail>("/catalog/api/v1/courses", {
    method: "POST",
    body: input,
    cache: "no-store",
  });
}

export async function updateCourse(
  courseId: string,
  input: CourseWriteInput,
): Promise<CourseDetail> {
  return gatewayFetch<CourseDetail>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}`,
    {
      method: "PUT",
      body: input,
      cache: "no-store",
    },
  );
}

export async function publishCourse(courseId: string): Promise<CourseDetail> {
  return gatewayFetch<CourseDetail>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/publish`,
    {
      method: "POST",
      cache: "no-store",
    },
  );
}

export async function createSection(
  courseId: string,
  input: SectionWriteInput,
): Promise<Section> {
  return gatewayFetch<Section>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/sections`,
    {
      method: "POST",
      body: input,
      cache: "no-store",
    },
  );
}

export async function updateSection(
  courseId: string,
  sectionId: string,
  input: SectionWriteInput,
): Promise<Section> {
  return gatewayFetch<Section>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/sections/${encodeURIComponent(sectionId)}`,
    {
      method: "PUT",
      body: input,
      cache: "no-store",
    },
  );
}

export async function deleteSection(
  courseId: string,
  sectionId: string,
): Promise<void> {
  await gatewayFetch<unknown>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/sections/${encodeURIComponent(sectionId)}`,
    {
      method: "DELETE",
      cache: "no-store",
    },
  );
}

export async function createLesson(
  courseId: string,
  sectionId: string,
  input: LessonWriteInput,
): Promise<Lesson> {
  return gatewayFetch<Lesson>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/sections/${encodeURIComponent(sectionId)}/lessons`,
    {
      method: "POST",
      body: input,
      cache: "no-store",
    },
  );
}

export async function updateLesson(
  courseId: string,
  sectionId: string,
  lessonId: string,
  input: LessonWriteInput,
): Promise<Lesson> {
  return gatewayFetch<Lesson>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/sections/${encodeURIComponent(sectionId)}/lessons/${encodeURIComponent(lessonId)}`,
    {
      method: "PUT",
      body: input,
      cache: "no-store",
    },
  );
}

export async function deleteLesson(
  courseId: string,
  sectionId: string,
  lessonId: string,
): Promise<void> {
  await gatewayFetch<unknown>(
    `/catalog/api/v1/courses/${encodeURIComponent(courseId)}/sections/${encodeURIComponent(sectionId)}/lessons/${encodeURIComponent(lessonId)}`,
    {
      method: "DELETE",
      cache: "no-store",
    },
  );
}
