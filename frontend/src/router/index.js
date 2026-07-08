// Vue Router konfiguracija
import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth.js'

const routes = [
  {
    path: '/',
    name: 'Dashboard',
    component: () => import('../views/DashboardView.vue')
  },
  {
    path: '/login',
    name: 'Login',
    component: () => import('../views/LoginView.vue')
  },
  {
    path: '/schedule',
    name: 'Schedule',
    component: () => import('../views/ScheduleView.vue')
  },
  {
    path: '/classrooms',
    name: 'Classrooms',
    component: () => import('../views/ClassroomListView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/classrooms/:id',
    name: 'ClassroomSchedule',
    component: () => import('../views/ClassroomScheduleView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/reservations',
    name: 'MyReservations',
    component: () => import('../views/MyReservationsView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/admin/classrooms',
    name: 'AdminClassrooms',
    component: () => import('../views/AdminClassroomsView.vue'),
    meta: { requiresAuth: true, requiresAdmin: true }
  },
  {
    path: '/admin/users',
    name: 'AdminUsers',
    component: () => import('../views/AdminUsersView.vue'),
    meta: { requiresAuth: true, requiresAdmin: true }
  },
  {
    path: '/admin/subjects',
    name: 'AdminSubjects',
    component: () => import('../views/AdminSubjectsView.vue'),
    meta: { requiresAuth: true, requiresAdmin: true }
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

// Navigacijski guard - provjeri autentifikaciju
router.beforeEach((to, from, next) => {
  const auth = useAuthStore()

  if (to.meta.requiresAuth && !auth.isLoggedIn) {
    // Korisnik nije prijavljen, preusmjeri na login
    next({ name: 'Login' })
  } else if (to.meta.requiresAdmin && !auth.isAdmin) {
    // Korisnik nije admin, preusmjeri na dashboard
    next({ name: 'Dashboard' })
  } else {
    next()
  }
})

export default router
