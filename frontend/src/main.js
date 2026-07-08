// Glavna datoteka - inicijalizacija Vue aplikacije
import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router/index.js'
import vuetify from './plugins/vuetify.js'
import { useAuthStore } from './stores/auth.js'
import './styles/edge-fixes.css'

const app = createApp(App)
const pinia = createPinia()

app.use(pinia)
app.use(router)
app.use(vuetify)

// Ucitaj korisnika iz localStorage prije renderiranja
const auth = useAuthStore()
auth.loadFromStorage()

app.mount('#app')
