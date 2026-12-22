import type { ReactNode } from 'react';

interface AuthCardProps {
  title: string;
  description?: ReactNode;
  children: ReactNode;
}

/** Centered column used by the sign-in related screens (reset password, invite). */
export default function AuthCard({ title, description, children }: AuthCardProps) {
  return (
    <main className="min-h-screen flex items-center justify-center p-6 sm:p-8 bg-background">
      <div className="w-full max-w-sm">
        <p className="text-xl font-bold tracking-tight mb-8">
          Oper<span className="text-accent">ix</span>
        </p>
        <h1 className="text-2xl font-bold mb-1">{title}</h1>
        {description && <p className="text-muted-foreground mb-8">{description}</p>}
        {children}
      </div>
    </main>
  );
}
