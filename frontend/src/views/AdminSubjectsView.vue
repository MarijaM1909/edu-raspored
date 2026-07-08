<template>
  <div>
    <div class="d-flex align-center mb-4">
      <h1 class="text-h4">
        <v-icon icon="mdi-book-open-variant" class="mr-2" />
        Upravljanje predmetima
      </h1>
      <v-spacer />
      <v-btn
        color="primary"
        prepend-icon="mdi-plus"
        @click="openDialog()"
      >
        Dodaj predmet
      </v-btn>
    </div>

    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
    </div>

    <!-- Tablica predmeta -->
    <v-card v-else>
      <v-data-table
        :headers="headers"
        :items="subjects"
        :items-per-page="10"
        class="elevation-0"
      >
        <!-- Opis -->
        <template v-slot:item.description="{ item }">
          {{ item.description || '-' }}
        </template>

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
          {{ editingSubject ? 'Uredi predmet' : 'Novi predmet' }}
        </v-card-title>

        <v-card-text>
          <v-form ref="formRef">
            <v-text-field
              v-model="form.name"
              label="Naziv"
              prepend-inner-icon="mdi-book-open-variant"
              :rules="[rules.required]"
              class="mb-2"
            />
            <v-text-field
              v-model="form.code"
              label="Šifra (npr. MAT, FIZ)"
              prepend-inner-icon="mdi-tag"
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
            @click="saveSubject"
          >
            {{ editingSubject ? 'Spremi' : 'Dodaj' }}
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Dialog za potvrdu brisanja -->
    <v-dialog v-model="deleteDialog" max-width="400">
      <v-card>
        <v-card-title>Obriši predmet</v-card-title>
        <v-card-text>
          Jeste li sigurni da želite obrisati predmet
          <strong>{{ subjectToDelete?.name }}</strong>?
          Postojeće rezervacije vezane za ovaj predmet ostat će bez predmeta.
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" @click="deleteDialog = false">Ne</v-btn>
          <v-btn
            color="error"
            variant="tonal"
            :loading="deleting"
            @click="deleteSubject"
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

const subjects = ref([])
const loading = ref(true)
const formDialog = ref(false)
const deleteDialog = ref(false)
const editingSubject = ref(null)
const subjectToDelete = ref(null)
const saving = ref(false)
const deleting = ref(false)
const formRef = ref(null)

const form = reactive({
  name: '',
  code: '',
  description: ''
})

const rules = {
  required: v => !!v || 'Ovo polje je obavezno'
}

const headers = [
  { title: 'Naziv', key: 'name' },
  { title: 'Šifra', key: 'code' },
  { title: 'Opis', key: 'description' },
  { title: 'Akcije', key: 'actions', sortable: false, align: 'center' }
]

async function fetchSubjects() {
  loading.value = true
  try {
    const response = await api.get('/subjects')
    subjects.value = response.data
  } catch (err) {
    console.error('Greška:', err)
  } finally {
    loading.value = false
  }
}

function openDialog(subject = null) {
  editingSubject.value = subject
  if (subject) {
    form.name = subject.name
    form.code = subject.code || ''
    form.description = subject.description || ''
  } else {
    form.name = ''
    form.code = ''
    form.description = ''
  }
  formDialog.value = true
}

async function saveSubject() {
  const { valid } = await formRef.value.validate()
  if (!valid) return

  saving.value = true
  try {
    const payload = {
      name: form.name,
      code: form.code || null,
      description: form.description || null
    }
    if (editingSubject.value) {
      await api.put(`/subjects/${editingSubject.value.id}`, payload)
      showSnackbar('Predmet uspješno ažuriran!')
    } else {
      await api.post('/subjects', payload)
      showSnackbar('Predmet uspješno dodan!')
    }
    formDialog.value = false
    fetchSubjects()
  } catch (err) {
    showSnackbar(err.response?.data?.message || 'Greška pri spremanju.', 'error')
  } finally {
    saving.value = false
  }
}

function confirmDelete(subject) {
  subjectToDelete.value = subject
  deleteDialog.value = true
}

async function deleteSubject() {
  deleting.value = true
  try {
    await api.delete(`/subjects/${subjectToDelete.value.id}`)
    showSnackbar('Predmet obrisan.', 'info')
    deleteDialog.value = false
    fetchSubjects()
  } catch (err) {
    showSnackbar('Greška pri brisanju predmeta.', 'error')
  } finally {
    deleting.value = false
  }
}

onMounted(() => {
  fetchSubjects()
})
</script>
