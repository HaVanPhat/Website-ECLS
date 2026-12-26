import { createBrowserRouter, Navigate } from 'react-router'
import AdminLayout from './components/admin/AdminLayout.tsx'
import AdminOnly from './components/admin/AdminOnly.tsx'
import Layout from './components/Layout.tsx'
import AboutPage from './pages/AboutPage.tsx'
import AdminAccountDetailPage from './pages/admin/AdminAccountDetailPage.tsx'
import AdminAccountPage from './pages/admin/AdminAccountPage.tsx'
import AdminActivityPage from './pages/admin/AdminActivityPage.tsx'
import AdminCategoryPage from './pages/admin/AdminCategoryPage.tsx'
import AdminOrderDetailPage from './pages/admin/AdminOrderDetailPage.tsx'
import AdminOrderListPage from './pages/admin/AdminOrderListPage.tsx'
import AdminProductListPage from './pages/admin/AdminProductListPage.tsx'
import AdminProductPage from './pages/admin/AdminProductPage.tsx'
import AdminRevenuePage from './pages/admin/AdminRevenuePage.tsx'
import AdminTaskPage from './pages/admin/AdminTaskPage.tsx'
import AddressListPage from './pages/AddressListPage.tsx'
import CartPage from './pages/CartPage.tsx'
import CheckoutPage from './pages/CheckoutPage.tsx'
import LoginPage from './pages/LoginPage.tsx'
import NotFoundPage from './pages/NotFoundPage.tsx'
import OrderDetailPage from './pages/OrderDetailPage.tsx'
import OrderListPage from './pages/OrderListPage.tsx'
import ProductDetailPage from './pages/ProductDetailPage.tsx'
import ProductListPage from './pages/ProductListPage.tsx'
import ProfilePage from './pages/ProfilePage.tsx'
import PublicProfilePage from './pages/PublicProfilePage.tsx'
import RegisterPage from './pages/RegisterPage.tsx'

// Địa chỉ nào thì hiện trang nào. Các trang con nằm trong khung Layout.
export const router = createBrowserRouter([
  {
    element: <Layout />,
    children: [
      { path: '/', element: <ProductListPage /> },
      { path: '/about', element: <AboutPage /> },
      { path: '/products/:id', element: <ProductDetailPage /> },
      { path: '/cart', element: <CartPage /> },
      { path: '/checkout', element: <CheckoutPage /> },
      { path: '/orders', element: <OrderListPage /> },
      { path: '/orders/:id', element: <OrderDetailPage /> },
      { path: '/addresses', element: <AddressListPage /> },
      { path: '/profile', element: <ProfilePage section="info" /> },
      { path: '/profile/settings', element: <ProfilePage section="settings" /> },
      { path: '/users/:id', element: <PublicProfilePage /> },
      { path: '/login', element: <LoginPage /> },
      { path: '/register', element: <RegisterPage /> },
      {
        // Trang quản trị dùng chung khung Layout. AdminLayout chặn người không phải nhân viên.
        path: '/admin',
        element: <AdminLayout />,
        children: [
          { index: true, element: <Navigate to="/admin/orders" replace /> },
          { path: 'orders', element: <AdminOrderListPage /> },
          { path: 'orders/:id', element: <AdminOrderDetailPage /> },
          { path: 'products', element: <AdminProductListPage /> },
          { path: 'products/new', element: <AdminProductPage /> },
          { path: 'products/:id', element: <AdminProductPage /> },
          { path: 'categories', element: <AdminCategoryPage /> },
          { path: 'tasks', element: <AdminTaskPage /> },
          { path: 'accounts', element: <AdminAccountPage /> },
          { path: 'accounts/:id', element: <AdminAccountDetailPage section="info" /> },
          { path: 'activities', element: <AdminActivityPage /> },
          {
            // AdminOnly chặn thêm nhân viên thường.
            element: <AdminOnly />,
            children: [
              { path: 'revenue', element: <AdminRevenuePage /> },
              { path: 'accounts/:id/settings', element: <AdminAccountDetailPage section="settings" /> },
            ],
          },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
