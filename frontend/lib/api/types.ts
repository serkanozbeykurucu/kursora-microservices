export type ResponseEnvelope<T> = {
  responseCode: number;
  message: string;
  data?: T;
};

export type Paginated<T> = {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
};

export type Category = {
  id: string;
  name: string;
  slug: string;
};

export type CourseSummary = {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  price: number;
  level: string;
  status: string;
  categoryName: string;
  instructorName: string;
  averageRating: number;
  ratingCount: number;
  enrollmentCount: number;
  thumbnailUrl: string | null;
  publishedAt: string | null;
};

export type Lesson = {
  id: string;
  title: string;
  durationMinutes: number;
  order: number;
  isPreview: boolean;
  videoUrl: string | null;
};

export type Section = {
  id: string;
  title: string;
  order: number;
  lessons: Lesson[];
};

export type CourseDetail = CourseSummary & {
  description: string;
  instructorId: string;
  categoryId: string;
  sections: Section[];
};

export type CourseSearchParams = {
  search?: string;
  categoryId?: string;
  level?: string;
  minPrice?: number;
  maxPrice?: number;
  minRating?: number;
  sort?: string;
  pageNumber?: number;
  pageSize?: number;
};

export type RatingSummary = {
  average: number;
  count: number;
  distribution: Record<string, number>;
};

export type Review = {
  id: string;
  courseId: string;
  userId: string;
  userName: string;
  rating: number;
  comment: string;
  createdAt: string;
  updatedAt: string | null;
};

export type User = {
  id: string;
  email: string;
  fullName: string;
  role: string;
  createdAt: string;
};

export type RegisteredUser = {
  id: string;
  email: string;
  fullName: string;
  role: string;
};

export type IdentityTokenResponse = {
  tokenType: string;
  accessToken: string;
  expiresIn: number;
  refreshToken: string;
};

export type RegisterableRole = "Student" | "Instructor";

export const RegisterableRoleValue = {
  Student: 1,
  Instructor: 2,
} as const;
