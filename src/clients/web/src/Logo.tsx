import { useId } from "react";
import { markGaps, markHalo, markLetters, markMiddle, markSize, markStroke } from "./brandMark";

export function Logo({ name }: { name: string }) {
  const id = useId();
  const half = markSize / 2;
  const gaps = markGaps.map((gap) => (
    <rect key={gap.y} y={gap.y} width={markSize} height={gap.height} fill="black" />
  ));

  return (
    <span className="logo">
      <svg className="logo-mark" viewBox={`0 0 ${markSize} ${markSize}`} aria-hidden="true">
        <linearGradient id={`${id}-sun`} x1="0" y1="0" x2="0" y2="1">
          <stop stopColor="var(--jj-gold)" />
          <stop offset={markMiddle} stopColor="var(--jj-pink)" />
          <stop offset="1" stopColor="var(--jj-accent)" />
        </linearGradient>
        <mask id={`${id}-cut`}>
          <circle cx={half} cy={half} r="30" fill="white" />
          {gaps}
          <path d={markLetters} fill="none" stroke="white" strokeWidth={markHalo} />
          <path d={markLetters} fill="none" stroke="black" strokeWidth={markStroke} />
        </mask>
        <rect width={markSize} height={markSize} fill={`url(#${id}-sun)`} mask={`url(#${id}-cut)`} />
      </svg>
      <span className="logo-name">{name}</span>
    </span>
  );
}
