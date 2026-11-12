type CourseThumbnailProps = {
  title: string;
  thumbnailUrl: string | null;
  priority?: boolean;
  sizes?: string;
  className?: string;
};

const PALETTES = [
  "from-[#1a4d3e] to-[#0f2f27]",
  "from-[#2a3d4a] to-[#121412]",
  "from-[#3d4a2a] to-[#1a4d3e]",
  "from-[#4a372a] to-[#2a2118]",
] as const;

function paletteForTitle(title: string): string {
  let hash = 0;
  for (let index = 0; index < title.length; index += 1) {
    hash = (hash + title.charCodeAt(index) * (index + 1)) % PALETTES.length;
  }

  return PALETTES[hash];
}

export function CourseThumbnail({
  title,
  className,
}: Pick<CourseThumbnailProps, "title" | "className"> &
  Partial<CourseThumbnailProps>) {
  const gradient = paletteForTitle(title);

  return (
    <div
      className={
        className ??
        "relative aspect-[16/10] overflow-hidden rounded-2xl"
      }
    >
      <div
        aria-hidden="true"
        className={`absolute inset-0 bg-gradient-to-br ${gradient}`}
      />
      <div
        aria-hidden="true"
        className="absolute inset-0 opacity-40"
        style={{
          backgroundImage:
            "radial-gradient(circle at 20% 20%, rgba(200,245,49,0.35), transparent 45%), radial-gradient(circle at 80% 70%, rgba(255,255,255,0.12), transparent 40%)",
        }}
      />
      <div className="absolute inset-0 flex items-end p-4 sm:p-5">
        <span className="line-clamp-3 font-display text-lg font-semibold leading-tight text-white sm:text-xl">
          {title}
        </span>
      </div>
    </div>
  );
}
