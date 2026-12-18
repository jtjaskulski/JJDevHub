import { Navigate, type RouteObject } from "react-router";
import { Callback } from "../auth/callback";
import { SessionGate } from "../auth/SessionGate";
import { LangGate } from "../LangGate";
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
