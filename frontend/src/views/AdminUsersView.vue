<template>
  <div>
    <div class="d-flex align-center mb-4">
      <h1 class="text-h4">
        <v-icon icon="mdi-account-group" class="mr-2" />
        Upravljanje korisnicima
      </h1>
      <v-spacer />
      <v-btn
        color="primary"
        prepend-icon="mdi-plus"
        @click="openCreateDialog"
      >
        Dodaj korisnika
      </v-btn>
    </div>

    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
    </div>

    <!-- Tablica korisnika -->
    <v-card v-else>
      <v-data-table
        :headers="headers"
        :items="users"
        :items-per-page="10"
        class="elevation-0"
      >
        <template v-slot:item.role="{ item }">
          <v-chip
            :color="item.role === 'admin' ? 'error' : 'primary'"
            size="small"
            variant="tonal"
          >
            {{ item.role === 'admin' ? 'Admin' : 'Predavač' }}
          </v-chip>
        </template>

        <template v-slot:item.actions="{ item }">
          <v-btn
            :icon="item.role === 'admin' ? 'mdi-shield-off' : 'mdi-shield-crown'"
            variant="text"
            :color="item.role === 'admin' ? 'warning' : 'success'"
            size="small"
            :title="item.role === 'admin' ? 'Makni admin' : 'Postavi admin'"
            :disabled="item.id === auth.user?.id"
            @click="toggleRole(item)"
          />
          <v-btn
            icon="mdi-delete"
            variant="text"
            color="error"
            size="small"
            :disabled="item.id === auth.user?.id"
            @click="confirmDelete(item)"
          />
        </template>
      </v-data-table>
    </v-card>

    <!-- Dialog za kreiranje korisnika -->
    <v-dialog v-model="createDialog" max-width="500" persistent>
      <v-card>
        <v-card-title>Novi korisnik</v-card-title>

        <v-card-text>
          <v-form ref="formRef">
            <v-row>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.firstName"
                  label="Ime"
                  prepend-inner-icon="mdi-account"
                  :rules="[rules.required]"
                />
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.lastName"
                  label="Prezime"
                  prepend-inner-icon="mdi-account"
                  :rules="[rules.required]"
                />
              </v-col>
            </v-row>
            <v-text-field
              v-model="form.email"
              label="Email"
              type="email"
              prepend-inner-icon="mdi-email"
              :rules="[rules.required, rules.email]"
              class="mb-2"
            />
            <v-select
              v-model="form.role"
              label="Uloga"
              :items="roleOptions"
              prepend-inner-icon="mdi-shield-account"
              class="mb-2"
            />
            <v-text-field
              v-model="form.password"
              label="Lozinka"
              type="password"
              prepend-inner-icon="mdi-lock"
              :rules="[rules.required, rules.minPassword]"
            />
          </v-form>
        </v-card-text>

        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" @click="createDialog = false">Odustani</v-btn>
          <v-btn
            color="primary"
            variant="tonal"
            :loading="saving"
            @click="createUser"
          >
            Dodaj
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Dialog za potvrdu brisanja -->
    <v-dialog v-model="deleteDialog" max-width="400">
      <v-card>
        <v-card-title>Obriši korisnika</v-card-title>
        <v-card-text>
          Jeste li sigurni da želite obrisati korisnika
          <strong>{{ userToDelete?.firstName }} {{ userToDelete?.lastName }}</strong>?
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" @click="deleteDialog = false">Ne</v-btn>
          <v-btn
            color="error"
            variant="tonal"
            :loading="deleting"
            @click="deleteUser"
          >
            Da, obriši
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted, inject } from 'vue'
import { useRouter } from 'vue-router'
import api from '../services/api.js'
import { useAuthStore } from '../stores/auth.js'

const auth = useAuthStore()
const router = useRouter()
const showSnackbar = inject('showSnackbar')

if (!auth.isAdmin) {
  router.push('/')
}

const users = ref([])
const loading = ref(true)
const createDialog = ref(false)
const deleteDialog = ref(false)
const userToDelete = ref(null)
const saving = ref(false)
const deleting = ref(false)
const formRef = ref(null)

const form = reactive({
  firstName: '',
  lastName: '',
  email: '',
  role: 'predavac',
  password: ''
})

const rules = {
  required: v => !!v || 'Ovo polje je obavezno',
  email: v => /.+@.+\..+/.test(v) || 'Unesite valjanu email adresu',
  minPassword: v => (!!v && v.length >= 6) || 'Lozinka mora imati barem 6 znakova'
}

const roleOptions = [
  { title: 'Predavač', value: 'predavac' },
  { title: 'Admin', value: 'admin' }
]

const headers = [
  { title: 'Ime', key: 'firstName' },
  { title: 'Prezime', key: 'lastName' },
  { title: 'Email', key: 'email' },
  { title: 'Uloga', key: 'role', align: 'center' },
  { title: 'Akcije', key: 'actions', sortable: false, align: 'center' }
]

async function fetchUsers() {
  loading.value = true
  try {
    const response = await api.get('/users')
    users.value = response.data
  } catch (err) {
    console.error('Greška:', err)
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  form.firstName = ''
  form.lastName = ''
  form.email = ''
  form.role = 'predavac'
  form.password = ''
  createDialog.value = true
}

async function createUser() {
  const { valid } = await formRef.value.validate()
  if (!valid) return

  saving.value = true
  try {
    await api.post('/users', { ...form })
    showSnackbar('Korisnik je uspješno kreiran.')
    createDialog.value = false
    fetchUsers()
  } catch (err) {
    const msg = err.response?.data?.message
      || err.response?.data?.title
      || err.message
      || 'Greška pri kreiranju korisnika.'
    showSnackbar(msg, 'error')
  } finally {
    saving.value = false
  }
}

async function toggleRole(user) {
  const newRole = user.role === 'admin' ? 'predavac' : 'admin'
  try {
    await api.put(`/users/${user.id}/role`, { role: newRole })
    showSnackbar(`Uloga promijenjena u "${newRole === 'admin' ? 'Admin' : 'Predavač'}".`)
    fetchUsers()
  } catch (err) {
    showSnackbar(err.response?.data?.message || 'Greška pri promjeni uloge.', 'error')
  }
}

function confirmDelete(user) {
  userToDelete.value = user
  deleteDialog.value = true
}

async function deleteUser() {
  deleting.value = true
  try {
    await api.delete(`/users/${userToDelete.value.id}`)
    showSnackbar('Korisnik obrisan.', 'info')
    deleteDialog.value = false
    fetchUsers()
  } catch (err) {
    showSnackbar(err.response?.data?.message || 'Greška pri brisanju korisnika.', 'error')
  } finally {
    deleting.value = false
  }
}

onMounted(() => {
  fetchUsers()
})
</script>
