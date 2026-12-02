import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { HomeRedirect, OtherRolesPage, RequireAuth } from './pages/guards'
import { LoginPage } from './pages/LoginPage'
import { SpecialistLayout } from './pages/specialist/SpecialistLayout'
import { MyDayPage } from './pages/specialist/MyDayPage'
import { QueuePage } from './pages/specialist/QueuePage'
import { MyRequestsPage } from './pages/specialist/MyRequestsPage'
import { HeadLayout } from './pages/head/HeadLayout'
import { InboxPage } from './pages/head/InboxPage'
import { BoardPage } from './pages/head/BoardPage'
import { TransfersPage } from './pages/head/TransfersPage'
import { TeamPage } from './pages/head/TeamPage'
import { HeadProjectsPage } from './pages/head/HeadProjectsPage'
import { ReportPage } from './pages/head/ReportPage'
import { ResourceLoadPage } from './pages/head/ResourceLoadPage'
import { SlaDashboardPage } from './pages/head/SlaDashboardPage'
import { PmLayout } from './pages/pm/PmLayout'
import { PmProjectsPage } from './pages/pm/PmProjectsPage'
import { ProjectPlanPage } from './pages/pm/ProjectPlanPage'
import { DirectorPulsePage } from './pages/pm/DirectorPulsePage'
import { AdminLayout } from './pages/admin/AdminLayout'
import { AdminTasksPage } from './pages/admin/AdminTasksPage'
import { AdminUsersPage } from './pages/admin/AdminUsersPage'
import { AdminRolesPage } from './pages/admin/AdminRolesPage'
import { AdminDepartmentsPage } from './pages/admin/AdminDepartmentsPage'
import { AdminIntegrationsPage } from './pages/admin/AdminIntegrationsPage'
import { AdminAuditPage } from './pages/admin/AdminAuditPage'
import { AdminWebhooksPage } from './pages/admin/AdminWebhooksPage'
import { MobileQuickPage } from './pages/MobileQuickPage'
import './app-ui.css'

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/" element={<HomeRedirect />} />

          <Route element={<RequireAuth role="admin" />}>
            <Route path="/admin" element={<AdminLayout />}>
              <Route index element={<AdminTasksPage />} />
              <Route path="users" element={<AdminUsersPage />} />
              <Route path="roles" element={<AdminRolesPage />} />
              <Route path="departments" element={<AdminDepartmentsPage />} />
              <Route path="audit" element={<AdminAuditPage />} />
              <Route path="webhooks" element={<AdminWebhooksPage />} />
              <Route path="integrations" element={<AdminIntegrationsPage />} />
            </Route>
          </Route>

          <Route element={<RequireAuth role="specialist" />}>
            <Route path="/specialist" element={<SpecialistLayout />}>
              <Route index element={<MyDayPage />} />
              <Route path="queue" element={<QueuePage />} />
              <Route path="requests" element={<MyRequestsPage />} />
            </Route>
          </Route>

          <Route element={<RequireAuth role="head" />}>
            <Route path="/head" element={<HeadLayout />}>
              <Route index element={<InboxPage />} />
              <Route path="board" element={<BoardPage />} />
              <Route path="transfers" element={<TransfersPage />} />
              <Route path="team" element={<TeamPage />} />
              <Route path="projects" element={<HeadProjectsPage />} />
              <Route path="report" element={<ReportPage />} />
              <Route path="load" element={<ResourceLoadPage />} />
              <Route path="sla" element={<SlaDashboardPage />} />
            </Route>
          </Route>

          <Route element={<RequireAuth role="pm" />}>
            <Route element={<PmLayout />}>
              <Route path="/pm/projects" element={<PmProjectsPage />} />
              <Route path="/pm/plan" element={<ProjectPlanPage />} />
              <Route path="/pm/pulse" element={<DirectorPulsePage />} />
            </Route>
          </Route>

          <Route element={<RequireAuth />}>
            <Route path="/mobile" element={<MobileQuickPage />} />
          </Route>

          <Route path="/other" element={<OtherRolesPage />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  )
}
