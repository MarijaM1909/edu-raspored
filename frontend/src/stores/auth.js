// Pinia store za autentifikaciju
import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import api from '../services/api.js'

export const useAuthStore = defineStore('auth', () => {
  // State
  const user = ref(null)
  const token = ref(null)

  // Getters
  const isLoggedIn = computed(() => !!token.value)
  const isAdmin = computed(() => user.value?.role === 'admin')
  // Oznaka uloge za prikaz
  const roleLabel = computed(() => (user.value?.role === 'admin' ? 'Admin' : 'Predavač'))

  // Ucitaj podatke iz localStorage kad se app pokrene
  function loadFromStorage() {
    const savedToken = localStorage.getItem('token')
    const savedUser = localStorage.getItem('user')
    if (savedToken && savedUser) {
      token.value = savedToken
      user.value = JSON.parse(savedUser)
    }
  }

  // Login akcija
  async function login(email, password) {
    const response = await api.post('/auth/login', { email, password })
    token.value = response.data.token
    user.value = response.data.user

    // Spremi u localStorage
    localStorage.setItem('token', response.data.token)
    localStorage.setItem('user', JSON.stringify(response.data.user))

    return response.data
  }

  // Odjava
  function logout() {
    token.value = null
    user.value = null
    localStorage.removeItem('token')
    localStorage.removeItem('user')
  }

  // Promjena lozinke
  async function changePassword(currentPassword, newPassword) {
    await api.post('/auth/change-password', { currentPassword, newPassword })
  }

  return {
    user,
    token,
    isLoggedIn,
    isAdmin,
    roleLabel,
    loadFromStorage,
    login,
    logout,
    changePassword
  }
})
