<template>
  <div class="login-page d-flex align-center justify-center">
    <v-card width="100%" max-width="400">
      <v-card-title class="text-center text-h5 pt-6">
          <v-icon icon="mdi-school" size="large" color="primary" class="mr-2" />
          EduRaspored
        </v-card-title>

        <v-card-text>
          <!-- Greska pri prijavi -->
          <v-alert
            v-if="error"
            type="error"
            variant="tonal"
            closable
            class="mb-4"
            @click:close="error = ''"
          >
            {{ error }}
          </v-alert>

          <v-form @submit.prevent="handleLogin" ref="formRef">
            <v-text-field
              v-model="email"
              label="Email"
              type="email"
              prepend-inner-icon="mdi-email"
              :rules="[rules.required, rules.email]"
              class="mb-2"
            />

            <v-text-field
              v-model="password"
              label="Lozinka"
              :type="showPassword ? 'text' : 'password'"
              prepend-inner-icon="mdi-lock"
              :append-inner-icon="showPassword ? 'mdi-eye-off' : 'mdi-eye'"
              @click:append-inner="showPassword = !showPassword"
              :rules="[rules.required]"
              class="mb-2"
            />

            <v-btn
              type="submit"
              color="primary"
              block
              size="large"
              :loading="loading"
              class="mt-2"
            >
              Prijavi se
            </v-btn>
          </v-form>
        </v-card-text>

    </v-card>
  </div>
</template>

<style scoped>
/* Puna visina bez overflowa (fluid container ima 16px paddinga gore/dolje) */
.login-page {
  min-height: calc(100vh - 32px);
}
</style>

<script setup>
import { ref, inject } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth.js'

const auth = useAuthStore()
const router = useRouter()
const showSnackbar = inject('showSnackbar')

const email = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)
const showPassword = ref(false)
const formRef = ref(null)

// Pravila za validaciju
const rules = {
  required: v => !!v || 'Ovo polje je obavezno',
  email: v => /.+@.+\..+/.test(v) || 'Unesite valjanu email adresu'
}

async function handleLogin() {
  // Validiraj formu
  const { valid } = await formRef.value.validate()
  if (!valid) return

  loading.value = true
  error.value = ''

  try {
    await auth.login(email.value, password.value)
    showSnackbar('Uspješna prijava!')
    router.push('/')
  } catch (err) {
    if (err.response?.status === 401) {
      error.value = 'Neispravan email ili lozinka.'
    } else {
      error.value = err.response?.data?.message || 'Prijava trenutno nije moguća. Pokušajte ponovo.'
    }
  } finally {
    loading.value = false
  }
}
</script>
