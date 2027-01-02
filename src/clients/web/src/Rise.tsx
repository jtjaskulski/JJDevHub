import { type ReactNode, useEffect, useLayoutEffect, useRef, useState } from "react";
import { motion, useScroll, useTransform } from "motion/react";
import { prefersReducedMotion } from "./webgl";

export function Rise({ children }: { children: ReactNode; when?: "mount" | "view" }) {
  const [shift, setShift] = useState(0);
  const [pageEnd, setPageEnd] = useState(false);
  const block = useRef<HTMLDivElement>(null);
  const reduce = prefersReducedMotion();
  const { scrollYProgress } = useScroll({
    target: block,
    offset: ["start end", "start 0.65"],
  });
  const x = useTransform(scrollYProgress, [0, 1], [-shift, 0]);
  const opacity = useTransform(scrollYProgress, [0, 1], [0, 1]);

  useLayoutEffect(() => {
    const node = block.current;
    if (node === null) {
      return;
    }

    function measure() {
      if (node === null) {
        return;
      }

      setShift(layoutLeft(node));
    }

    measure();
    window.addEventListener("resize", measure);
    return () => {
      window.removeEventListener("resize", measure);
    };
  }, []);

  useEffect(() => {
    function update() {
      const maxScroll = document.documentElement.scrollHeight - window.innerHeight;
      setPageEnd(maxScroll <= 0 || window.scrollY >= maxScroll - 1);
    }

    update();
    window.addEventListener("scroll", update, { passive: true });
    window.addEventListener("resize", update);
    return () => {
      window.removeEventListener("scroll", update);
      window.removeEventListener("resize", update);
    };
  }, []);

  if (reduce) {
    return <div ref={block} className="rise">{children}</div>;
  }

  return (
    <motion.div ref={block} className="rise" style={pageEnd ? { x: 0, opacity: 1 } : { x, opacity }}>
      {children}
    </motion.div>
  );
}

function layoutLeft(node: HTMLElement): number {
  let left = 0;
  let current: HTMLElement | null = node;
  while (current !== null) {
    left += current.offsetLeft;
    const parent: Element | null = current.offsetParent;
    current = parent instanceof HTMLElement ? parent : null;
  }

  return Math.max(0, Math.round(left - window.scrollX));
}
