<template>
  <div>
    <h1 class="text-h4 mb-4">
      <v-icon icon="mdi-door" class="mr-2" />
      Učionice
    </h1>

    <!-- Filteri, pretraga i sortiranje -->
    <v-card class="mb-4">
      <v-card-text>
        <v-row align="start">
          <v-col cols="12" sm="5">
            <v-text-field
              v-model="search"
              label="Pretraži po nazivu"
              prepend-inner-icon="mdi-magnify"
              clearable
              hide-details
            />
          </v-col>
          <v-col cols="12" sm="4">
            <v-text-field
              v-model.number="filters.minCapacity"
              label="Min. kapacitet"
              type="number"
              prepend-inner-icon="mdi-account-group"
              :rules="[capacityRule]"
              clearable
              @update:model-value="fetchClassrooms"
            />
          </v-col>
          <v-col cols="12" sm="3">
            <v-select
              v-model="sortDir"
              :items="sortOptions"
              label="Sortiraj"
              prepend-inner-icon="mdi-sort-alphabetical-variant"
              hide-details
            />
          </v-col>
        </v-row>
      </v-card-text>
    </v-card>

    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
      <p class="mt-4 text-grey">Učitavanje učionica...</p>
    </div>

    <!-- Prazna lista -->
    <v-alert
      v-else-if="displayedClassrooms.length === 0"
      type="info"
      variant="tonal"
      class="mt-4"
    >
      Nema pronađenih učionica s odabranim kriterijima.
    </v-alert>

    <!-- Grid učionica -->
    <v-row v-else>
      <v-col
        v-for="classroom in displayedClassrooms"
        :key="classroom.id"
        cols="12"
        sm="6"
        md="4"
        lg="3"
      >
        <v-card
          class="classroom-card"
          hover
          @click="$router.push(`/classrooms/${classroom.id}`)"
        >
          <v-card-title>
            <v-icon icon="mdi-door" class="mr-2" color="primary" />
            {{ classroom.name }}
          </v-card-title>

          <v-card-text>
            <div class="d-flex align-center mb-2">
              <v-icon icon="mdi-account-group" size="small" class="mr-2" />
              <span>Kapacitet: {{ classroom.capacity }}</span>
            </div>
            <div v-if="classroom.description" class="text-body-2 text-grey mt-2">
              {{ classroom.description }}
            </div>
          </v-card-text>

          <v-card-actions>
            <v-btn
              variant="text"
              color="primary"
              prepend-icon="mdi-calendar"
              @click.stop="$router.push(`/classrooms/${classroom.id}`)"
            >
              Raspored
            </v-btn>
            <v-spacer />
            <v-btn
              v-if="auth.isLoggedIn"
              variant="tonal"
              color="secondary"
              prepend-icon="mdi-plus"
              @click.stop="openReservation(classroom)"
            >
              Rezerviraj
            </v-btn>
          </v-card-actions>
        </v-card>
      </v-col>
    </v-row>

    <!-- Dialog za rezervaciju -->
    <ReservationDialog
      v-model="showReservationDialog"
      :classroom-id="selectedClassroomId"
      @saved="onReservationSaved"
    />
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted, inject } from 'vue'
import api from '../services/api.js'
import { useAuthStore } from '../stores/auth.js'
import ReservationDialog from '../components/ReservationDialog.vue'

const auth = useAuthStore()
const showSnackbar = inject('showSnackbar')

const classrooms = ref([])
const loading = ref(true)
const showReservationDialog = ref(false)
const selectedClassroomId = ref(null)

const filters = reactive({
  minCapacity: null,
})

// Pretraga i sortiranje po nazivu
const search = ref('')
const sortDir = ref('asc')
const sortOptions = [
  { title: 'Naziv (A-Ž)', value: 'asc' },
  { title: 'Naziv (Ž-A)', value: 'desc' },
]

// Validacija: samo pozitivan cijeli broj
const capacityRule = v => (v === null || v === '' || (Number.isInteger(Number(v)) && Number(v) >= 1)) || 'Unesite cijeli broj veći od 0'

// Učionice nakon pretrage i sortiranja po nazivu (kapacitet se filtrira na serveru)
const displayedClassrooms = computed(() => {
  let list = classrooms.value
  const q = (search.value || '').trim().toLowerCase()
  if (q) list = list.filter(c => c.name.toLowerCase().includes(q))
  list = [...list].sort((a, b) => a.name.localeCompare(b.name, 'hr', { numeric: true }))
  if (sortDir.value === 'desc') list.reverse()
  return list
})

// Dohvati učionice s filterima
async function fetchClassrooms() {
  loading.value = true
  try {
    const params = {}
    if (filters.minCapacity && Number(filters.minCapacity) >= 1) params.minCapacity = Number(filters.minCapacity)
    const response = await api.get('/classrooms', { params })
    classrooms.value = response.data
  } catch (err) {
    console.error('Greška pri dohvaćanju učionica:', err)
  } finally {
    loading.value = false
  }
}

// Otvori dialog za rezervaciju
function openReservation(classroom) {
  selectedClassroomId.value = classroom.id
  showReservationDialog.value = true
}

function onReservationSaved() {
  // Dialog sam prikazuje potvrdu; lista učionica se ne mijenja
}

onMounted(() => {
  fetchClassrooms()
})
</script>

<style scoped>
.classroom-card {
  cursor: pointer;
  transition: transform 0.2s;
}
.classroom-card:hover {
  transform: translateY(-2px);
}
</style>
