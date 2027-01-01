import { Navigate, type RouteObject } from "react-router";
import { Callback } from "../auth/callback";
import { SessionGate } from "../auth/SessionGate";
import { LangGate } from "../LangGate";
import { OwnerRoute } from "../OwnerRoute";
import { RouteTitle } from "../RouteTitle";
import { CourseScreen } from "../screens/CourseScreen";
import { CoursesScreen } from "../screens/CoursesScreen";
import { CvScreen } from "../screens/CvScreen";
import { HomeScreen } from "../screens/HomeScreen";
import { LessonScreen } from "../screens/LessonScreen";
import { NoteScreen } from "../screens/NoteScreen";
import { NotesScreen } from "../screens/NotesScreen";
import { RecruiterContactScreen } from "../screens/RecruiterContactScreen";
import { StudentContactScreen } from "../screens/StudentContactScreen";
import { TechnologyScreen } from "../screens/TechnologyScreen";
import { Shell } from "../Shell";
import { StudentRoute } from "../StudentRoute";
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
          {
            element: <OwnerRoute />,
            children: [
              {
                index: true,
                lazy: () => import("../intranet/IntranetHome").then((module) => ({ Component: module.IntranetHome })),
              },
              {
                path: "cv",
                lazy: () => import("../intranet/CvEditor").then((module) => ({ Component: module.CvEditor })),
              },
              {
                path: "news",
                lazy: () => import("../intranet/NoteList").then((module) => ({ Component: module.NoteList })),
              },
              {
                path: "news/new",
                lazy: () => import("../intranet/NoteCreate").then((module) => ({ Component: module.NoteCreate })),
              },
              {
                path: "news/:slug",
                lazy: () => import("../intranet/NoteEditor").then((module) => ({ Component: module.NoteEditor })),
              },
              {
                path: "courses",
                lazy: () => import("../intranet/CourseList").then((module) => ({ Component: module.CourseList })),
              },
              {
                path: "courses/new",
                lazy: () => import("../intranet/CourseCreate").then((module) => ({ Component: module.CourseCreate })),
              },
              {
                path: "courses/:slug",
                lazy: () => import("../intranet/CourseEditor").then((module) => ({ Component: module.CourseEditor })),
              },
              {
                path: "courses/:slug/new",
                lazy: () => import("../intranet/LessonCreate").then((module) => ({ Component: module.LessonCreate })),
              },
              {
                path: "courses/:slug/:lesson",
                lazy: () => import("../intranet/LessonEditor").then((module) => ({ Component: module.LessonEditor })),
              },
              {
                path: "catalog",
                lazy: () => import("../intranet/CatalogScreen").then((module) => ({ Component: module.CatalogScreen })),
              },
              {
                path: "invites",
                lazy: () => import("../intranet/InviteScreen").then((module) => ({ Component: module.InviteScreen })),
              },
              {
                path: "contact/students",
                lazy: () => import("../intranet/StudentInbox").then((module) => ({ Component: module.StudentInbox })),
              },
              {
                path: "contact/recruiters",
                lazy: () => import("../intranet/RecruiterInbox").then((module) => ({ Component: module.RecruiterInbox })),
              },
              { path: "*", element: <RouteTitle titleKey="error.notFound" /> },
            ],
          },
        ],
      },
      {
        path: "/:lang",
        element: <LangGate />,
        children: [
          {
            element: <Shell />,
            children: [
              { index: true, element: <HomeScreen /> },
              { path: "cv", element: <CvScreen /> },
              { path: "technologies/:slug", element: <TechnologyScreen /> },
              { path: "courses", element: <CoursesScreen /> },
              { path: "courses/:slug", element: <CourseScreen /> },
              { path: "courses/:slug/:lesson", element: <LessonScreen /> },
              { path: "notes", element: <NotesScreen /> },
              { path: "notes/:slug", element: <NoteScreen /> },
              { path: "contact", element: <RecruiterContactScreen /> },
              {
                path: "student/contact",
                element: <StudentRoute />,
                children: [{ index: true, element: <StudentContactScreen /> }],
              },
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
