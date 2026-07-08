// Axios instanca za komunikaciju s backendom
import axios from 'axios'

const api = axios.create({
  baseURL: 'http://localhost:5000/api'
})

// Interceptor koji dodaje JWT token na svaki request
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

export default api
