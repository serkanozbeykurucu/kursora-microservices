import { RegisterForm } from "@/components/auth/RegisterForm";
import { Container } from "@/components/layout/Container";

export const metadata = {
  title: "Create account",
};

export default function RegisterPage() {
  return (
    <Container className="flex justify-center py-16 sm:py-24">
      <div className="w-full max-w-md space-y-6 rounded-2xl border border-border bg-card p-7 shadow-[0_18px_40px_-28px_rgba(18,20,18,0.45)] sm:p-9">
        <div className="space-y-2">
          <h1 className="font-display text-3xl font-semibold tracking-tight text-ink">
            Create account
          </h1>
          <p className="text-sm text-muted-foreground">
            Join as a student or instructor.
          </p>
        </div>
        <RegisterForm />
      </div>
    </Container>
  );
}
