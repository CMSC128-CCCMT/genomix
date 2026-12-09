import { createBrowserRouter, Navigate, Outlet, RouterProvider } from 'react-router-dom'
import { AuthProvider } from './auth/AuthProvider'
import RequireAuth from './auth/RequireAuth'
import AppShell from './layouts/AppShell'
import LoginPage from './pages/LoginPage'
import WorkflowsIndexPage from './pages/workflows/WorkflowsIndexPage'
import WorkflowEditorPage from './pages/workflows/WorkflowEditorPage'
import UploadsPage from './pages/UploadsPage'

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
            { path: '/', element: <Navigate to="/workflows" replace /> },
            { path: '/workflows', element: <WorkflowsIndexPage /> },
            { path: '/workflows/:workflowId', element: <WorkflowEditorPage /> },
            { path: '/uploads', element: <UploadsPage /> },
          ],
        }],
      },
      { path: '*', element: <Navigate to="/workflows" replace /> },
    ],
  },
])

export default function App() {
  return <RouterProvider router={router} />
}
