<template>
  <!-- Popover koji izlazi iz avatara (kao na Gmailu) -->
  <v-menu
    v-model="menu"
    :location="location"
    :close-on-content-click="false"
    offset="10"
  >
    <template v-slot:activator="{ props }">
      <slot name="activator" :props="props" />
    </template>

    <v-card min-width="300" rounded="lg">
      <!-- Zaglavlje s avatarom -->
      <div class="text-center pt-5 pb-3 px-4">
        <v-avatar color="secondary" size="72" class="mb-2">
          <span class="text-h5">{{ initials }}</span>
        </v-avatar>
        <div class="text-subtitle-1 font-weight-medium">
          {{ auth.user?.firstName }} {{ auth.user?.lastName }}
        </div>
        <div class="text-body-2 text-medium-emphasis">{{ auth.user?.email }}</div>
        <v-chip :color="auth.isAdmin ? 'error' : 'primary'" size="small" class="mt-2">
          {{ auth.roleLabel }}
        </v-chip>
      </div>

      <v-divider />

      <v-list density="comfortable" nav>
        <v-list-item
          prepend-icon="mdi-lock-reset"
          title="Promijeni lozinku"
          @click="openPasswordDialog"
        />
        <v-list-item
          prepend-icon="mdi-logout"
          title="Odjava"
          base-color="error"
          @click="onLogout"
        />
      </v-list>
    </v-card>
  </v-menu>

  <!-- Zaseban dijalog za promjenu lozinke -->
  <v-dialog v-model="passwordDialog" max-width="420">
    <v-card>
      <v-card-title class="d-flex align-center pt-4">
        <v-icon icon="mdi-lock-reset" class="mr-2" />
        Promjena lozinke
      </v-card-title>
      <v-card-text>
        <v-form ref="passwordForm" @submit.prevent="submitPassword">
          <v-text-field
            v-model="currentPassword"
            type="password"
            label="Trenutna lozinka"
            prepend-inner-icon="mdi-lock"
            :rules="[rules.required]"
            class="mb-2"
          />
          <v-text-field
            v-model="newPassword"
            type="password"
            label="Nova lozinka"
            prepend-inner-icon="mdi-lock-plus"
            :rules="[rules.required, rules.min]"
            class="mb-2"
          />
          <v-text-field
            v-model="confirmPassword"
            type="password"
            label="Potvrdi novu lozinku"
            prepend-inner-icon="mdi-lock-check"
            :rules="[rules.required, rules.match]"
          />
        </v-form>
      </v-card-text>
      <v-card-actions class="px-4 pb-4">
        <v-spacer />
        <v-btn variant="text" @click="passwordDialog = false">Odustani</v-btn>
        <v-btn
          color="primary"
          variant="flat"
          :loading="loading"
          prepend-icon="mdi-content-save"
          @click="submitPassword"
        >
          Spremi
        </v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<script setup>
import { ref, computed, inject } from 'vue'
import { useAuthStore } from '../stores/auth.js'

defineProps({
  // Odakle popover izlazi (npr. 'bottom end' za app-bar, 'end' za drawer)
  location: { type: String, default: 'bottom end' }
})
const emit = defineEmits(['logout'])

const auth = useAuthStore()
const showSnackbar = inject('showSnackbar')

const menu = ref(false)

// Inicijali korisnika (npr. "AK")
const initials = computed(() => {
  const f = auth.user?.firstName?.[0] || ''
  const l = auth.user?.lastName?.[0] || ''
  return (f + l).toUpperCase()
})

// Promjena lozinke
const passwordDialog = ref(false)
const passwordForm = ref(null)
const currentPassword = ref('')
const newPassword = ref('')
const confirmPassword = ref('')
const loading = ref(false)

const rules = {
  required: (v) => !!v || 'Obavezno polje',
  min: (v) => (v && v.length >= 6) || 'Najmanje 6 znakova',
  match: (v) => v === newPassword.value || 'Lozinke se ne podudaraju'
}

function resetPasswordForm() {
  currentPassword.value = ''
  newPassword.value = ''
  confirmPassword.value = ''
  passwordForm.value?.resetValidation()
}

function openPasswordDialog() {
  menu.value = false
  resetPasswordForm()
  passwordDialog.value = true
}

async function submitPassword() {
  const { valid } = await passwordForm.value.validate()
  if (!valid) return

  loading.value = true
  try {
    await auth.changePassword(currentPassword.value, newPassword.value)
    showSnackbar('Lozinka je uspješno promijenjena.', 'success')
    passwordDialog.value = false
  } catch (err) {
    showSnackbar(err.response?.data?.message || 'Greška pri promjeni lozinke.', 'error')
  } finally {
    loading.value = false
  }
}

// Odjava - App.vue obavlja stvarnu odjavu
function onLogout() {
  menu.value = false
  emit('logout')
}
</script>
