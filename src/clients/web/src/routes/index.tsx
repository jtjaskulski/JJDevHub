import { Navigate, type RouteObject } from "react-router";
import { Callback } from "../auth/callback";
import { SessionGate } from "../auth/SessionGate";
import { LangGate } from "../LangGate";
import { RouteTitle } from "../RouteTitle";
import { Shell } from "../Shell";
import { Login } from "./Login";
import { Register } from "./Register";

export const routes: RouteObject[] = [
  {
    element: <SessionGate />,
    children: [
      {
        path: "/login",
        element: <Shell />,
        children: [{ index: true, element: <Login /> }],
      },
      {
        path: "/register",
        element: <Shell />,
        children: [{ index: true, element: <Register /> }],
      },
      {
        path: "/callback",
        element: <Shell />,
        children: [{ index: true, element: <Callback /> }],
      },
      {
        path: "/intranet",
        element: <Shell />,
        children: [
          { index: true, element: <RouteTitle titleKey="nav.intranet" /> },
          { path: "cv", element: <RouteTitle titleKey="nav.cv" /> },
          { path: "news", element: <RouteTitle titleKey="nav.notes" /> },
          { path: "courses", element: <RouteTitle titleKey="nav.courses" /> },
          { path: "contact/students", element: <RouteTitle titleKey="inbox.students.title" /> },
          { path: "contact/recruiters", element: <RouteTitle titleKey="inbox.recruiters.title" /> },
          { path: "*", element: <RouteTitle titleKey="error.notFound" /> },
        ],
      },
      {
        path: "/:lang",
        element: <LangGate />,
        children: [
          {
            element: <Shell />,
            children: [
              { index: true, element: <RouteTitle titleKey="nav.home" /> },
              { path: "cv", element: <RouteTitle titleKey="nav.cv" /> },
              { path: "technologies/:slug", element: <RouteTitle titleKey="/:lang/technologies/:slug" /> },
              { path: "courses", element: <RouteTitle titleKey="nav.courses" /> },
              { path: "courses/:slug", element: <RouteTitle titleKey="/:lang/courses/:slug" /> },
              { path: "courses/:slug/:lesson", element: <RouteTitle titleKey="/:lang/courses/:slug/:lesson" /> },
              { path: "notes", element: <RouteTitle titleKey="nav.notes" /> },
              { path: "notes/:slug", element: <RouteTitle titleKey="/:lang/notes/:slug" /> },
              { path: "contact", element: <RouteTitle titleKey="contact.recruiter.title" /> },
              { path: "student/contact", element: <RouteTitle titleKey="contact.student.title" /> },
              { path: "*", element: <RouteTitle titleKey="error.notFound" /> },
            ],
          },
        ],
      },
      { path: "/", element: <Navigate to="/pl" replace /> },
      { path: "*", element: <Navigate to="/pl" replace /> },
    ],
  },
];
