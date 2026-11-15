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

export type UserRole = "Student" | "Instructor" | "Admin";

export const RegisterableRoleValue = {
  Student: 1,
  Instructor: 2,
} as const;

export const CourseLevelValue = {
  Beginner: 0,
  Intermediate: 1,
  Advanced: 2,
} as const;

export type CourseLevelName = keyof typeof CourseLevelValue;

export type CourseWriteInput = {
  title: string;
  shortDescription: string;
  description: string;
  price: number;
  level: number;
  categoryId: string;
  thumbnailUrl?: string | null;
};

export type SectionWriteInput = {
  title: string;
  order: number;
};

export type LessonWriteInput = {
  title: string;
  durationMinutes: number;
  order: number;
  isPreview: boolean;
  videoUrl?: string | null;
};

export type CategoryWriteInput = {
  name: string;
};

export type UpdateUserInput = {
  fullName: string;
  role: UserRole;
};

export type UserSearchParams = {
  search?: string;
  role?: string;
  pageNumber?: number;
  pageSize?: number;
};

export type CartItem = {
  courseId: string;
  title: string;
  price: number;
  instructorId: string;
  thumbnailUrl: string | null;
};

export type Cart = {
  id: string;
  userId: string;
  items: CartItem[];
  totalAmount: number;
};

export type OrderItem = {
  courseId: string;
  title: string;
  price: number;
  instructorId: string;
};

export type Order = {
  id: string;
  orderNumber: string;
  userId: string;
  userEmail: string;
  userFullName: string;
  status: string;
  totalAmount: number;
  paidAt: string | null;
  failureReason: string | null;
  items: OrderItem[];
  createdAt: string;
};

export type Enrollment = {
  id: string;
  courseId: string;
  orderId: string;
  createdAt: string;
};

export type EnrollmentCheck = {
  courseId: string;
  isEnrolled: boolean;
};

export type AppNotification = {
  id: string;
  type: string;
  title: string;
  body: string;
  sentAt: string | null;
  readAt: string | null;
  createdAt: string;
};

export type UnreadCount = {
  count: number;
};

export type CheckoutResult =
  | { outcome: "paid"; order: Order; message: string }
  | { outcome: "payment_failed"; order: Order; message: string };
