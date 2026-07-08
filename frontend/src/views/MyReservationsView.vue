<template>
  <div>
    <h1 class="text-h4 mb-4">
      <v-icon icon="mdi-calendar" class="mr-2" />
      Moje rezervacije
    </h1>

    <!-- Filter po statusu -->
    <v-row class="mb-4">
      <v-col cols="12" sm="4">
        <v-select
          v-model="statusFilter"
          :items="statusOptions"
          label="Filter po statusu"
          prepend-inner-icon="mdi-filter"
          clearable
        />
      </v-col>
    </v-row>

    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
    </div>

    <!-- Tablica -->
    <v-card v-else>
      <v-data-table
        :headers="headers"
        :items="filteredReservations"
        :items-per-page="10"
        class="elevation-0"
      >
        <!-- Kolona za učionicu -->
        <template v-slot:item.classroom="{ item }">
          {{ item.classroom?.name || 'N/A' }}
        </template>

        <!-- Kolona za predmet -->
        <template v-slot:item.subject="{ item }">
          <v-chip v-if="item.subject" size="small" color="primary" variant="tonal">
            {{ item.subject.code ? `${item.subject.code} - ${item.subject.name}` : item.subject.name }}
          </v-chip>
          <span v-else class="text-grey">-</span>
        </template>

        <!-- Kolona za datum -->
        <template v-slot:item.date="{ item }">
          {{ formatDate(item.date) }}
        </template>

        <!-- Kolona za vrijeme -->
        <template v-slot:item.time="{ item }">
          {{ item.startTime }} - {{ item.endTime }}
        </template>

        <!-- Kolona za status -->
        <template v-slot:item.status="{ item }">
          <v-chip
            :color="item.status === 'cancelled' ? 'error' : 'success'"
            variant="tonal"
            size="small"
          >
            {{ item.status === 'cancelled' ? 'Otkazano' : 'Aktivna' }}
          </v-chip>
        </template>

        <!-- Akcije -->
        <template v-slot:item.actions="{ item }">
          <v-btn
            v-if="item.status !== 'cancelled'"
            icon="mdi-pencil"
            variant="text"
            color="primary"
            size="small"
            :disabled="hasStarted(item)"
            :title="hasStarted(item) ? 'Rezervacija je već započela' : 'Uredi'"
            @click="openEdit(item)"
          />
          <v-btn
            v-if="item.status !== 'cancelled'"
            icon="mdi-cancel"
            variant="text"
            color="error"
            size="small"
            :disabled="hasStarted(item)"
            :title="hasStarted(item) ? 'Rezervacija je već započela' : 'Otkaži'"
            @click="confirmCancel(item)"
          />
        </template>

        <!-- Prazna tablica -->
        <template v-slot:no-data>
          <div class="text-center py-4">
            <v-icon icon="mdi-calendar-blank" size="60" color="grey" />
            <p class="mt-2 text-grey">Nemate rezervacija.</p>
            <v-btn
              color="primary"
              variant="tonal"
              to="/classrooms"
              class="mt-2"
            >
              Pregledaj učionice
            </v-btn>
          </div>
        </template>
      </v-data-table>
    </v-card>

    <!-- Dialog za uređivanje rezervacije -->
    <ReservationDialog
      v-model="editDialog"
      :reservation="editingReservation"
      @saved="onEditSaved"
    />

    <!-- Dialog za potvrdu otkazivanja -->
    <v-dialog v-model="cancelDialog" max-width="400">
      <v-card>
        <v-card-title>Otkaži rezervaciju</v-card-title>
        <v-card-text>
          Jeste li sigurni da želite otkazati ovu rezervaciju?
          <div v-if="selectedReservation" class="mt-2">
            <strong>{{ selectedReservation.classroom?.name }}</strong><br />
            {{ formatDate(selectedReservation.date) }},
            {{ selectedReservation.startTime }} - {{ selectedReservation.endTime }}
          </div>
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" @click="cancelDialog = false">Ne</v-btn>
          <v-btn
            color="error"
            variant="tonal"
            :loading="cancelling"
            @click="cancelReservation"
          >
            Da, otkaži
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, inject } from 'vue'
import api from '../services/api.js'
import ReservationDialog from '../components/ReservationDialog.vue'

const showSnackbar = inject('showSnackbar')

const reservations = ref([])
const loading = ref(true)
const cancelDialog = ref(false)
const selectedReservation = ref(null)
const cancelling = ref(false)
const statusFilter = ref(null)
const editDialog = ref(false)
const editingReservation = ref(null)

// Opcije za filter
const statusOptions = [
  { title: 'Aktivne', value: 'active' },
  { title: 'Otkazane', value: 'cancelled' }
]

// Zaglavlja tablice
const headers = [
  { title: 'Učionica', key: 'classroom', sortable: false },
  { title: 'Predmet', key: 'subject', sortable: false },
  { title: 'Datum', key: 'date' },
  { title: 'Vrijeme', key: 'time', sortable: false },
  { title: 'Napomena', key: 'purpose' },
  { title: 'Status', key: 'status' },
  { title: 'Akcije', key: 'actions', sortable: false, align: 'center' }
]

// Filtrirane rezervacije
const filteredReservations = computed(() => {
  if (!statusFilter.value) return reservations.value
  return reservations.value.filter(r => r.status === statusFilter.value)
})

// Dohvati moje rezervacije
async function fetchReservations() {
  loading.value = true
  try {
    const response = await api.get('/reservations/my')
    reservations.value = response.data
  } catch (err) {
    console.error('Greška pri dohvaćanju rezervacija:', err)
  } finally {
    loading.value = false
  }
}

// Je li rezervacija već započela (start je prošao)
function hasStarted(r) {
  if (!r) return false
  const dateStr = (r.date || '').substring(0, 10)
  const timeStr = (r.startTime || '00:00').substring(0, 5)
  const start = new Date(`${dateStr}T${timeStr}:00`)
  return !isNaN(start) && start.getTime() <= Date.now()
}

// Otvori dialog za uređivanje
function openEdit(reservation) {
  if (hasStarted(reservation)) return
  editingReservation.value = reservation
  editDialog.value = true
}

function onEditSaved() {
  editingReservation.value = null
  fetchReservations()
}

// Otvori dialog za potvrdu otkazivanja
function confirmCancel(reservation) {
  if (hasStarted(reservation)) {
    showSnackbar('Rezervacija koja je već započela ne može se otkazati.', 'error')
    return
  }
  selectedReservation.value = reservation
  cancelDialog.value = true
}

// Otkaži rezervaciju
async function cancelReservation() {
  cancelling.value = true
  try {
    await api.put(`/reservations/${selectedReservation.value.id}/cancel`)
    showSnackbar('Rezervacija je otkazana.', 'info')
    cancelDialog.value = false
    fetchReservations() // Osvježi listu
  } catch (err) {
    const msg = typeof err.response?.data === 'string' ? err.response.data : null
    showSnackbar(msg || 'Greška pri otkazivanju rezervacije.', 'error')
    cancelDialog.value = false
    fetchReservations()
  } finally {
    cancelling.value = false
  }
}

// Formatiraj datum
function formatDate(dateStr) {
  if (!dateStr) return ''
  const date = new Date(dateStr)
  return date.toLocaleDateString('hr-HR')
}

onMounted(() => {
  fetchReservations()
})
</script>
