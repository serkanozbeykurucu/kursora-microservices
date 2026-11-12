import { CategoryStrip } from "@/components/home/CategoryStrip";
import { CourseRail } from "@/components/home/CourseRail";
import { Hero } from "@/components/home/Hero";
import { getCategories, searchCourses } from "@/lib/api/catalog";

export default async function HomePage() {
  const [categories, popularPage, newestPage] = await Promise.all([
    getCategories().catch(() => []),
    searchCourses({ sort: "Popular", pageNumber: 1, pageSize: 6 }).catch(
      () => null,
    ),
    searchCourses({ sort: "Newest", pageNumber: 1, pageSize: 6 }).catch(
      () => null,
    ),
  ]);

  return (
    <>
      <Hero />
      <CategoryStrip categories={categories} />
      <CourseRail
        title="Popular"
        courses={popularPage?.items ?? []}
        viewAllHref="/courses?sort=Popular"
      />
      <CourseRail
        title="Newest"
        courses={newestPage?.items ?? []}
        viewAllHref="/courses?sort=Newest"
      />
    </>
  );
}
