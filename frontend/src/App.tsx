import { createBrowserRouter, Navigate, Outlet, RouterProvider } from 'react-router-dom'
import { AuthProvider } from './auth/AuthProvider'
import RequireAuth from './auth/RequireAuth'
import AppShell from './layouts/AppShell'
import LoginPage from './pages/LoginPage'
import HomePage from './pages/HomePage'
import WorkflowsIndexPage from './pages/workflows/WorkflowsIndexPage'
import WorkflowEditorPage from './pages/workflows/WorkflowEditorPage'

function AppProviders() {
  return (
    <AuthProvider><Outlet /></AuthProvider>
  )
}

const router = createBrowserRouter([
  {
    element: <AppProviders />,
    children: [
      { path: '/login', element: <LoginPage /> },
      {
        element: <RequireAuth />,
        children: [{
          element: <AppShell />,
          children: [
            { path: '/', element: <HomePage /> },
            { path: '/workflows', element: <WorkflowsIndexPage /> },
            { path: '/workflows/:workflowId', element: <WorkflowEditorPage /> },
          ],
        }],
      },
      { path: '*', element: <Navigate to="/" replace /> },
    ],
  },
])

export default function App() {
  return <RouterProvider router={router} />
}
