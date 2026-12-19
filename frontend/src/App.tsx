import { Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthProvider'
import { LoginPage } from './auth/LoginPage'
import { RegisterPage } from './auth/RegisterPage'
import { ForgotPasswordPage, ResetPasswordPage } from './auth/RecoveryPages'
import { VerificationRoute } from './auth/VerificationPage'
import { AccountLayout, AdminRoute, DashboardPage, GuestRoute, HomePage, NotFoundPage, ProtectedRoute } from './components/SitePages'
import { DiscoveryPage, ListingDetailPage, ListingEditorPage, MyListingsPage, WishlistPage } from './items/ItemPages'
import { EditPublicProfilePage, PublicProfilePage } from './profiles/ProfilePages'
import { BorrowHandoverScanPage, BorrowingPage } from './borrowing/BorrowingPage'
import { DonationsPage } from './donations/DonationsPage'
import { ExchangesPage } from './exchanges/ExchangesPage'
import { NotificationProvider } from './notifications/NotificationProvider'
import { MessagesPage } from './messages/MessagesPage'
import { CommunityRequestsPage } from './community/CommunityRequestsPage'
import { ThemePreview } from './theme/ThemePreview'
import { AboutPage, ContactPage } from './components/InfoPages'

export default function App() {
  return (
    <AuthProvider>
      <NotificationProvider>
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/about" element={<AboutPage />} />
        <Route path="/contact" element={<ContactPage />} />
        <Route path="/listings" element={<DiscoveryPage />} />
        <Route path="/community-requests" element={<CommunityRequestsPage />} />
        <Route path="/listings/:id" element={<ListingDetailPage />} />
        <Route path="/members/:id" element={<PublicProfilePage />} />
        <Route element={<GuestRoute />}>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/verify/email" element={<VerificationRoute step="email" />} />
          <Route path="/verify/phone" element={<VerificationRoute step="phone" />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/reset-password" element={<ResetPasswordPage />} />
        </Route>
        <Route element={<ProtectedRoute />}>
          <Route path="/listings/new" element={<ListingEditorPage mode="create" />} />
          <Route path="/listings/mine" element={<MyListingsPage />} />
          <Route path="/wishlist" element={<WishlistPage />} />
          <Route path="/profile/edit" element={<EditPublicProfilePage />} />
          <Route path="/borrowing" element={<BorrowingPage />} />
          <Route path="/borrowing/scan" element={<BorrowHandoverScanPage />} />
          <Route path="/borrowing/return/scan" element={<BorrowHandoverScanPage kind="return" />} />
          <Route path="/donations" element={<DonationsPage />} />
          <Route path="/exchanges" element={<ExchangesPage />} />
          <Route path="/messages" element={<MessagesPage />} />
          <Route path="/messages/:id" element={<MessagesPage />} />
          <Route path="/listings/:id/edit" element={<ListingEditorPage mode="edit" />} />
          <Route element={<AccountLayout />}>
            <Route path="/dashboard" element={<DashboardPage />} />
            <Route path="/admin" element={<AdminRoute />} />
          </Route>
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Routes>
      <ThemePreview />
      </NotificationProvider>
    </AuthProvider>
  )
}
