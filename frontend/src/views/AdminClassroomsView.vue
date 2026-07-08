<template>
  <div>
    <div class="d-flex align-center mb-4">
      <h1 class="text-h4">
        <v-icon icon="mdi-cog" class="mr-2" />
        Upravljanje učionicama
      </h1>
      <v-spacer />
      <v-btn
        color="primary"
        prepend-icon="mdi-plus"
        @click="openDialog()"
      >
        Dodaj učionicu
      </v-btn>
    </div>

    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
    </div>

    <!-- Tablica učionica -->
    <v-card v-else>
      <v-card-text class="pb-0">
        <v-text-field
          v-model="search"
          label="Pretraži po nazivu"
          prepend-inner-icon="mdi-magnify"
          clearable
          hide-details
          density="compact"
          style="max-width: 320px"
        />
      </v-card-text>
      <v-data-table
        :headers="headers"
        :items="classrooms"
        :search="search"
        :sort-by="sortBy"
        :items-per-page="10"
        class="elevation-0"
      >
        <!-- Akcije -->
        <template v-slot:item.actions="{ item }">
          <v-btn
            icon="mdi-pencil"
            variant="text"
            color="primary"
            size="small"
            @click="openDialog(item)"
          />
          <v-btn
            icon="mdi-delete"
            variant="text"
            color="error"
            size="small"
            @click="confirmDelete(item)"
          />
        </template>
      </v-data-table>
    </v-card>

    <!-- Dialog za dodavanje/uređivanje -->
    <v-dialog v-model="formDialog" max-width="500" persistent>
      <v-card>
        <v-card-title>
          {{ editingClassroom ? 'Uredi učionicu' : 'Nova učionica' }}
        </v-card-title>

        <v-card-text>
          <v-form ref="formRef">
            <v-text-field
              v-model="form.name"
              label="Naziv"
              prepend-inner-icon="mdi-door"
              :rules="[rules.required]"
              class="mb-2"
            />
            <v-text-field
              v-model.number="form.capacity"
              label="Kapacitet"
              type="number"
              prepend-inner-icon="mdi-account-group"
              :rules="[rules.required]"
              class="mb-2"
            />
            <v-textarea
              v-model="form.description"
              label="Opis"
              variant="outlined"
              rows="3"
            />
          </v-form>
        </v-card-text>

        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" @click="formDialog = false">Odustani</v-btn>
          <v-btn
            color="primary"
            variant="tonal"
            :loading="saving"
            @click="saveClassroom"
          >
            {{ editingClassroom ? 'Spremi' : 'Dodaj' }}
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Dialog za potvrdu brisanja -->
    <v-dialog v-model="deleteDialog" max-width="400">
      <v-card>
        <v-card-title>Obriši učionicu</v-card-title>
        <v-card-text>
          Jeste li sigurni da želite obrisati učionicu
          <strong>{{ classroomToDelete?.name }}</strong>?
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" @click="deleteDialog = false">Ne</v-btn>
          <v-btn
            color="error"
            variant="tonal"
            :loading="deleting"
            @click="deleteClassroom"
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

// Provjeri je li korisnik admin
if (!auth.isAdmin) {
  router.push('/')
}

const classrooms = ref([])
const loading = ref(true)
const search = ref('')
const sortBy = ref([{ key: 'name', order: 'asc' }])
const formDialog = ref(false)
const deleteDialog = ref(false)
const editingClassroom = ref(null)
const classroomToDelete = ref(null)
const saving = ref(false)
const deleting = ref(false)
const formRef = ref(null)

const form = reactive({
  name: '',
  capacity: null,
  description: ''
})

const rules = {
  required: v => !!v || 'Ovo polje je obavezno'
}

const headers = [
  { title: 'Naziv', key: 'name' },
  { title: 'Kapacitet', key: 'capacity' },
  { title: 'Akcije', key: 'actions', sortable: false, align: 'center' }
]

// Dohvati sve učionice
async function fetchClassrooms() {
  loading.value = true
  try {
    const response = await api.get('/classrooms')
    classrooms.value = response.data
  } catch (err) {
    console.error('Greška:', err)
  } finally {
    loading.value = false
  }
}

// Otvori dialog za dodavanje/uređivanje
function openDialog(classroom = null) {
  editingClassroom.value = classroom
  if (classroom) {
    // Popuni formu s postojećim podacima
    form.name = classroom.name
    form.capacity = classroom.capacity
    form.description = classroom.description || ''
  } else {
    // Resetiraj formu
    form.name = ''
    form.capacity = null
    form.description = ''
  }
  formDialog.value = true
}

// Spremi učionicu (dodaj ili uredi)
async function saveClassroom() {
  const { valid } = await formRef.value.validate()
  if (!valid) return

  saving.value = true
  try {
    if (editingClassroom.value) {
      // Uređivanje
      await api.put(`/classrooms/${editingClassroom.value.id}`, { ...form })
      showSnackbar('Učionica uspješno ažurirana!')
    } else {
      // Dodavanje
      await api.post('/classrooms', { ...form })
      showSnackbar('Učionica uspješno dodana!')
    }
    formDialog.value = false
    fetchClassrooms()
  } catch (err) {
    showSnackbar(err.response?.data?.message || 'Greška pri spremanju.', 'error')
  } finally {
    saving.value = false
  }
}

// Otvori dialog za potvrdu brisanja
function confirmDelete(classroom) {
  classroomToDelete.value = classroom
  deleteDialog.value = true
}

// Obriši učionicu
async function deleteClassroom() {
  deleting.value = true
  try {
    await api.delete(`/classrooms/${classroomToDelete.value.id}`)
    showSnackbar('Učionica obrisana.', 'info')
    deleteDialog.value = false
    fetchClassrooms()
  } catch (err) {
    showSnackbar('Greška pri brisanju učionice.', 'error')
  } finally {
    deleting.value = false
  }
}

onMounted(() => {
  fetchClassrooms()
})
</script>
