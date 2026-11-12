"use client";

import { useRouter, useSearchParams } from "next/navigation";
import { useState, useTransition } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { Category } from "@/lib/api/types";

const LEVELS = ["Beginner", "Intermediate", "Advanced"] as const;
const SORTS = [
  { value: "Newest", label: "Newest" },
  { value: "Popular", label: "Popular" },
  { value: "Rating", label: "Rating" },
  { value: "PriceAsc", label: "Price: low to high" },
  { value: "PriceDesc", label: "Price: high to low" },
] as const;

type CourseFiltersProps = {
  categories: Category[];
};

export function CourseFilters({ categories }: CourseFiltersProps) {
  const router = useRouter();
  const searchParams = useSearchParams();
  const [isPending, startTransition] = useTransition();

  const [search, setSearch] = useState(searchParams.get("search") ?? "");
  const [categoryId, setCategoryId] = useState(
    searchParams.get("categoryId") ?? "",
  );
  const [level, setLevel] = useState(searchParams.get("level") ?? "");
  const [minPrice, setMinPrice] = useState(searchParams.get("minPrice") ?? "");
  const [maxPrice, setMaxPrice] = useState(searchParams.get("maxPrice") ?? "");
  const [minRating, setMinRating] = useState(
    searchParams.get("minRating") ?? "",
  );
  const [sort, setSort] = useState(searchParams.get("sort") ?? "Newest");

  function applyFilters(event: React.FormEvent<HTMLFormElement>): void {
    event.preventDefault();

    const params = new URLSearchParams();
    if (search.trim()) {
      params.set("search", search.trim());
    }
    if (categoryId) {
      params.set("categoryId", categoryId);
    }
    if (level) {
      params.set("level", level);
    }
    if (minPrice) {
      params.set("minPrice", minPrice);
    }
    if (maxPrice) {
      params.set("maxPrice", maxPrice);
    }
    if (minRating) {
      params.set("minRating", minRating);
    }
    if (sort && sort !== "Newest") {
      params.set("sort", sort);
    }
    params.set("pageNumber", "1");

    startTransition(() => {
      const query = params.toString();
      router.push(query ? `/courses?${query}` : "/courses");
    });
  }

  function clearFilters(): void {
    setSearch("");
    setCategoryId("");
    setLevel("");
    setMinPrice("");
    setMaxPrice("");
    setMinRating("");
    setSort("Newest");
    startTransition(() => {
      router.push("/courses");
    });
  }

  return (
    <form
      onSubmit={applyFilters}
      className="space-y-4 rounded-2xl border border-border bg-card p-5 shadow-[0_12px_30px_-24px_rgba(18,20,18,0.5)]"
    >
      <div className="space-y-2">
        <Label htmlFor="search">Search</Label>
        <Input
          id="search"
          name="search"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          placeholder="Title or description"
        />
      </div>

      <div className="space-y-2">
        <Label htmlFor="categoryId">Category</Label>
        <select
          id="categoryId"
          name="categoryId"
          value={categoryId}
          onChange={(event) => setCategoryId(event.target.value)}
          className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
        >
          <option value="">All categories</option>
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
      </div>

      <div className="space-y-2">
        <Label htmlFor="level">Level</Label>
        <select
          id="level"
          name="level"
          value={level}
          onChange={(event) => setLevel(event.target.value)}
          className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
        >
          <option value="">Any level</option>
          {LEVELS.map((levelOption) => (
            <option key={levelOption} value={levelOption}>
              {levelOption}
            </option>
          ))}
        </select>
      </div>

      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-2">
          <Label htmlFor="minPrice">Min price</Label>
          <Input
            id="minPrice"
            name="minPrice"
            type="number"
            min={0}
            step="0.01"
            value={minPrice}
            onChange={(event) => setMinPrice(event.target.value)}
          />
        </div>
        <div className="space-y-2">
          <Label htmlFor="maxPrice">Max price</Label>
          <Input
            id="maxPrice"
            name="maxPrice"
            type="number"
            min={0}
            step="0.01"
            value={maxPrice}
            onChange={(event) => setMaxPrice(event.target.value)}
          />
        </div>
      </div>

      <div className="space-y-2">
        <Label htmlFor="minRating">Min rating</Label>
        <Input
          id="minRating"
          name="minRating"
          type="number"
          min={0}
          max={5}
          step="0.1"
          value={minRating}
          onChange={(event) => setMinRating(event.target.value)}
        />
      </div>

      <div className="space-y-2">
        <Label htmlFor="sort">Sort</Label>
        <select
          id="sort"
          name="sort"
          value={sort}
          onChange={(event) => setSort(event.target.value)}
          className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
        >
          {SORTS.map((sortOption) => (
            <option key={sortOption.value} value={sortOption.value}>
              {sortOption.label}
            </option>
          ))}
        </select>
      </div>

      <div className="flex flex-col gap-2 pt-1">
        <Button
          type="submit"
          disabled={isPending}
          className="btn-press h-10 rounded-full bg-forest text-chalk hover:bg-forest/90"
        >
          {isPending ? "Applying…" : "Apply filters"}
        </Button>
        <Button
          type="button"
          variant="outline"
          onClick={clearFilters}
          disabled={isPending}
          className="h-10 rounded-full"
        >
          Clear
        </Button>
      </div>
    </form>
  );
}
