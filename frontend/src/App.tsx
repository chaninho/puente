import { Navigate, Route, Routes } from 'react-router-dom'
import { AppShell } from '@/components/AppShell'
import { ProtectedRoute, PublicOnlyRoute } from '@/components/RouteGuards'
import { LandingPage } from '@/pages/public/LandingPage'
import { LoginPage } from '@/pages/auth/LoginPage'
import { RegisterPage } from '@/pages/auth/RegisterPage'
import { ForgotPasswordPage } from '@/pages/auth/ForgotPasswordPage'
import { VerifyEmailPage } from '@/pages/auth/VerifyEmailPage'
import { DashboardPage } from '@/pages/app/DashboardPage'
import { ProfilePage } from '@/pages/profile/ProfilePage'
import { OffersPage } from '@/pages/offers/OffersPage'
import { OfferDetailPage } from '@/pages/offers/OfferDetailPage'
import { OfferFormPage } from '@/pages/offers/OfferFormPage'
import { MyOffersPage } from '@/pages/offers/MyOffersPage'
import { OfferApplicationsPage } from '@/pages/offers/OfferApplicationsPage'
import { StudentsPage } from '@/pages/students/StudentsPage'
import { StudentDetailPage } from '@/pages/students/StudentDetailPage'
import { MyApplicationsPage } from '@/pages/applications/MyApplicationsPage'
import { ConnectionsPage } from '@/pages/connections/ConnectionsPage'
import { ConnectionDetailPage } from '@/pages/connections/ConnectionDetailPage'
import { ReputationPage } from '@/pages/reputation/ReputationPage'
import { NotificationsPage } from '@/pages/notifications/NotificationsPage'
import { AdminCatalogsPage } from '@/pages/admin/AdminCatalogsPage'
import { AdminSettingsPage } from '@/pages/admin/AdminSettingsPage'
import { AdminReviewPage } from '@/pages/admin/AdminReviewPage'
import { NotFoundPage } from '@/pages/NotFoundPage'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<LandingPage />} />

      <Route element={<PublicOnlyRoute />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/registro" element={<RegisterPage />} />
        <Route path="/recuperar" element={<ForgotPasswordPage />} />
        <Route path="/restablecer" element={<Navigate to="/recuperar" replace />} />
        <Route path="/verificar" element={<VerifyEmailPage />} />
      </Route>

      <Route element={<ProtectedRoute />}>
        <Route element={<AppShell />}>
          <Route path="/app" element={<DashboardPage />} />
          <Route path="/perfil" element={<ProfilePage />} />
          <Route path="/notificaciones" element={<NotificationsPage />} />
          <Route path="/reputacion/:id" element={<ReputationPage />} />

          <Route path="/ofertas" element={<OffersPage />} />
          <Route path="/ofertas/:id" element={<OfferDetailPage />} />

          <Route element={<ProtectedRoute roles={['Empleador']} />}>
            <Route path="/ofertas/nueva" element={<OfferFormPage />} />
            <Route path="/ofertas/:id/editar" element={<OfferFormPage />} />
            <Route path="/mis-ofertas" element={<MyOffersPage />} />
            <Route path="/mis-ofertas/:id/postulaciones" element={<OfferApplicationsPage />} />
            <Route path="/estudiantes" element={<StudentsPage />} />
            <Route path="/estudiantes/:id" element={<StudentDetailPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Estudiante']} />}>
            <Route path="/postulaciones" element={<MyApplicationsPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Estudiante', 'Empleador']} />}>
            <Route path="/propuestas" element={<Navigate to="/conexiones?tab=Pendiente" replace />} />
            <Route path="/conexiones" element={<ConnectionsPage />} />
            <Route path="/conexiones/:id" element={<ConnectionDetailPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Administrador']} />}>
            <Route path="/admin" element={<DashboardPage />} />
            <Route path="/admin/catalogos" element={<AdminCatalogsPage />} />
            <Route path="/admin/umbrales" element={<AdminSettingsPage />} />
            <Route path="/admin/revision" element={<AdminReviewPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}
