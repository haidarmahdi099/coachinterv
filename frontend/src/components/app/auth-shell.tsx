import type { ReactNode } from "react";

import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { BrandMark } from "@/components/app/bits";

export function AuthShell({
  title,
  sub,
  children,
  footer,
}: {
  title: string;
  sub: string;
  children: ReactNode;
  footer?: ReactNode;
}) {
  return (
    <div className="relative grid min-h-screen place-items-center overflow-hidden bg-background px-5 py-12 text-foreground">
      <div className="grid-bg absolute inset-0" />
      <div className="animate-blob absolute -top-24 left-1/4 h-96 w-96 rounded-full bg-primary/20 blur-3xl" />
      <div
        className="animate-blob absolute right-10 bottom-10 h-80 w-80 rounded-full bg-accent/20 blur-3xl"
        style={{ animationDelay: "-5s" }}
      />
      <div className="relative w-full max-w-md">
        <BrandMark className="mb-8 justify-center" />
        <div className="glass rounded-3xl p-8 shadow-glow">
          <h1 className="text-2xl font-bold tracking-tight">{title}</h1>
          <p className="mt-2 text-sm text-muted-foreground">{sub}</p>
          <div className="mt-6">{children}</div>
        </div>
        {footer && <p className="mt-6 text-center text-sm text-muted-foreground">{footer}</p>}
      </div>
    </div>
  );
}

export function Field({
  id,
  label,
  error,
  hint,
  ...props
}: { id: string; label: string; error?: string | undefined; hint?: string } & React.ComponentProps<
  typeof Input
>) {
  return (
    <div className="space-y-2">
      <Label htmlFor={id}>{label}</Label>
      <Input
        id={id}
        aria-invalid={!!error}
        aria-describedby={error ? `${id}-err` : undefined}
        {...props}
      />
      {hint && !error && <p className="text-xs text-muted-foreground">{hint}</p>}
      {error && (
        <p id={`${id}-err`} className="text-xs text-destructive">
          {error}
        </p>
      )}
    </div>
  );
}

export function FormError({ message }: { message: string | null }) {
  if (!message) return null;
  return (
    <p role="alert" className="rounded-xl bg-destructive/10 px-4 py-3 text-sm text-destructive">
      {message}
    </p>
  );
}
