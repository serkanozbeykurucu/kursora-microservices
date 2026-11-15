"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  deleteUserAction,
  updateUserAction,
} from "@/lib/actions/admin-users";
import type { User } from "@/lib/api/types";
import {
  adminUserSchema,
  type AdminUserFormValues,
} from "@/lib/validation/admin-user";
import { formatDateTime } from "@/lib/format";

type UserEditFormProps = {
  user: User;
};

export function UserEditForm({ user }: UserEditFormProps) {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<AdminUserFormValues>({
    resolver: zodResolver(adminUserSchema),
    defaultValues: {
      fullName: user.fullName,
      role: user.role as AdminUserFormValues["role"],
    },
  });

  async function onSubmit(values: AdminUserFormValues): Promise<void> {
    setFormError(null);
    setSuccessMessage(null);

    const actionResult = await updateUserAction(user.id, values);
    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    setSuccessMessage(actionResult.message ?? "User updated.");
    router.refresh();
  }

  async function handleDelete(): Promise<void> {
    const confirmed = window.confirm(
      `Delete user "${user.email}"? This soft-deletes the account.`,
    );
    if (!confirmed) {
      return;
    }

    setIsDeleting(true);
    setFormError(null);
    setSuccessMessage(null);
    const actionResult = await deleteUserAction(user.id);
    setIsDeleting(false);

    if (!actionResult.ok) {
      setFormError(actionResult.message);
      return;
    }

    router.refresh();
  }

  return (
    <li className="space-y-4 border-b border-border/60 py-5 last:border-b-0">
      <div className="space-y-1">
        <p className="font-medium text-ink">{user.email}</p>
        <p className="text-xs text-muted-foreground">
          Joined {formatDateTime(user.createdAt)}
        </p>
      </div>

      <form
        onSubmit={handleSubmit(onSubmit)}
        className="grid gap-3 sm:grid-cols-[1fr_12rem_auto_auto]"
      >
        <div className="space-y-2">
          <Label htmlFor={`fullName-${user.id}`}>Full name</Label>
          <Input
            id={`fullName-${user.id}`}
            aria-invalid={Boolean(errors.fullName)}
            {...register("fullName")}
          />
          {errors.fullName ? (
            <p className="text-sm text-destructive">
              {errors.fullName.message}
            </p>
          ) : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor={`role-${user.id}`}>Role</Label>
          <select
            id={`role-${user.id}`}
            className="h-8 w-full rounded-lg border border-input bg-transparent px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50"
            aria-invalid={Boolean(errors.role)}
            {...register("role")}
          >
            <option value="Student">Student</option>
            <option value="Instructor">Instructor</option>
            <option value="Admin">Admin</option>
          </select>
          {errors.role ? (
            <p className="text-sm text-destructive">{errors.role.message}</p>
          ) : null}
        </div>

        <div className="flex items-end">
          <Button
            type="submit"
            disabled={isSubmitting || isDeleting}
            className="btn-press h-8 rounded-full bg-forest px-4 text-chalk hover:bg-forest/90"
          >
            {isSubmitting ? "Saving…" : "Save"}
          </Button>
        </div>

        <div className="flex items-end">
          <Button
            type="button"
            variant="outline"
            disabled={isSubmitting || isDeleting}
            onClick={handleDelete}
            className="h-8 rounded-full text-destructive"
          >
            {isDeleting ? "Deleting…" : "Delete"}
          </Button>
        </div>
      </form>

      {formError ? (
        <p className="text-sm text-destructive" role="alert">
          {formError}
        </p>
      ) : null}
      {successMessage ? (
        <p className="text-sm text-forest" role="status">
          {successMessage}
        </p>
      ) : null}
    </li>
  );
}
