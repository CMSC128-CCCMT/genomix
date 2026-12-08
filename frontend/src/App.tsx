import { Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthProvider'
import RequireAuth from './auth/RequireAuth'
import AppShell from './layouts/AppShell'
import LoginPage from './pages/LoginPage'
import HomePage from './pages/HomePage'
import WorkflowsIndexPage from './pages/workflows/WorkflowsIndexPage'
import WorkflowEditorPage from './pages/workflows/WorkflowEditorPage'

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        {/* No sidebar here: the login page is its own page */}
        <Route path="/login" element={<LoginPage />} />

        {/* Everything below needs a logged-in user and gets the sidebar */}
        <Route element={<RequireAuth />}>
          <Route element={<AppShell />}>
            <Route path="/" element={<HomePage />} />
            <Route path="/workflows" element={<WorkflowsIndexPage />} />
            <Route path="/workflows/:workflowId" element={<WorkflowEditorPage />} />
          </Route>
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </AuthProvider>
  )
}