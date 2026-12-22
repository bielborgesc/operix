import { cn, getInitials } from '@/lib/utils';

// Dark enough for white initials to pass WCAG AA.
const AVATAR_COLORS = ['bg-primary', 'bg-accent', 'bg-success', 'bg-purple-700', 'bg-slate-600', 'bg-teal-700'];

/** Same person, same color, wherever and in whatever order they appear. */
function colorFor(seed: string): string {
  let hash = 0;
  for (const char of seed) hash = (hash * 31 + char.charCodeAt(0)) >>> 0;
  return AVATAR_COLORS[hash % AVATAR_COLORS.length];
}

interface AvatarProps {
  name: string;
  /** Stable id used to pick the color; defaults to the name. */
  seed?: string;
  className?: string;
}

export default function Avatar({ name, seed, className }: AvatarProps) {
  return (
    <span
      aria-hidden
      className={cn('inline-flex shrink-0 items-center justify-center rounded-full font-semibold text-white', colorFor(seed ?? name), className)}
    >
      {getInitials(name)}
    </span>
  );
}
