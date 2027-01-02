import { type ReactNode } from "react";
import { Rise } from "./Rise";

export function PageSection({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="home-section">
      <Rise>
        <h2>{title}</h2>
      </Rise>
      {children}
    </section>
  );
}
