"use client";

import { useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

const ROLE_OPTIONS = ["", "Student", "Instructor", "Admin"] as const;

export function UserFilters() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const [search, setSearch] = useState(searchParams.get("search") ?? "");
  const [role, setRole] = useState(searchParams.get("role") ?? "");

  function applyFilters(): void {
    const nextParams = new URLSearchParams();
    if (search.trim()) {
      nextParams.set("search", search.trim());
    }
    if (role) {
      nextParams.set("role", role);
    }

    const query = nextParams.toString();
    router.push(query ? `/admin/users?${query}` : "/admin/users");
  }

  function clearFilters(): void {
    setSearch("");
    setRole("");
    router.push("/admin/users");
  }

  return (
    <form
      className="grid gap-4 rounded-2xl border border-border/70 bg-card/50 p-5 sm:grid-cols-[1fr_12rem_auto_auto]"
      onSubmit={(event) => {
        event.preventDefault();
        applyFilters();
      }}
    >
      <div className="space-y-2">
        <Label htmlFor="search">Search</Label>
        <Input
          id="search"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          placeholder="Email or name"
        />
      </div>
      <div className="space-y-2">
        <Label htmlFor="role">Role</Label>
        <select
          id="role"
          value={role}
          onChange={(event) => setRole(event.target.value)}
          className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
        >
          {ROLE_OPTIONS.map((roleOption) => (
            <option key={roleOption || "all"} value={roleOption}>
              {roleOption || "All roles"}
            </option>
          ))}
        </select>
      </div>
      <div className="flex items-end">
        <Button
          type="submit"
          className="btn-press h-8 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90"
        >
          Filter
        </Button>
      </div>
      <div className="flex items-end">
        <Button
          type="button"
          variant="outline"
          className="h-8 rounded-full"
          onClick={clearFilters}
        >
          Clear
        </Button>
      </div>
    </form>
  );
}
