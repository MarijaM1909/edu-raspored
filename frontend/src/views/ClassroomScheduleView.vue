<template>
  <div>
    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
    </div>

    <template v-else-if="classroom">
      <!-- Informacije o učionici -->
      <v-card class="mb-4">
        <v-card-title class="text-h5">
          <v-icon icon="mdi-door" class="mr-2" color="primary" />
          {{ classroom.name }}
        </v-card-title>
        <v-card-text>
          <v-row>
            <v-col cols="auto">
              <v-chip prepend-icon="mdi-account-group" variant="tonal">
                Kapacitet: {{ classroom.capacity }}
              </v-chip>
            </v-col>
          </v-row>
          <p v-if="classroom.description" class="mt-3 text-body-1">
            {{ classroom.description }}
          </p>
        </v-card-text>
      </v-card>

      <!-- Odabir datuma i gumb za rezervaciju -->
      <v-row class="mb-4" align="center">
        <v-col cols="auto" class="d-flex align-center ga-2">
          <v-btn icon="mdi-chevron-left" variant="tonal" size="small" @click="changeDay(-1)" />
          <v-btn variant="tonal" size="small" prepend-icon="mdi-calendar-today" @click="goToday">
            Danas
          </v-btn>
          <v-btn icon="mdi-chevron-right" variant="tonal" size="small" @click="changeDay(1)" />
        </v-col>
        <v-col cols="12" sm="4" md="3">
          <v-text-field
            v-model="selectedDate"
            label="Datum"
            type="date"
            prepend-inner-icon="mdi-calendar"
            density="compact"
            hide-details
            @update:model-value="fetchReservations"
          />
        </v-col>
        <v-col cols="auto">
          <v-btn
            v-if="auth.isLoggedIn"
            color="primary"
            prepend-icon="mdi-plus"
            @click="openCreate"
          >
            Nova rezervacija
          </v-btn>
        </v-col>
        <v-col cols="auto">
          <v-btn
            variant="tonal"
            color="secondary"
            prepend-icon="mdi-timetable"
            :to="`/schedule`"
          >
            Tjedni raspored
          </v-btn>
        </v-col>
      </v-row>

      <!-- Raspored - vizualni prikaz -->
      <v-card>
        <v-card-title>
          <v-icon icon="mdi-clock" class="mr-2" />
          Raspored za {{ formatDate(selectedDate) }}
        </v-card-title>

        <v-card-text>
          <div class="schedule-container">
            <!-- Vremenska linija od 8:00 do 20:00 -->
            <div
              v-for="slot in slots"
              :key="slot"
              class="time-slot"
              :class="{ 'is-reserved': isHourReserved(slot), 'slot-half': slot % 60 !== 0 }"
            >
              <div class="time-label">{{ formatSlot(slot) }}</div>
              <div class="time-content">
                <!-- Prikazi rezervaciju ako pocinje u ovom slotu -->
                <v-card
                  v-if="getReservationAtHour(slot)"
                  color="primary"
                  variant="tonal"
                  class="reservation-block"
                  density="compact"
                  :style="canEditReservation(getReservationAtHour(slot)) ? 'cursor: pointer' : ''"
                  @click="onReservationClick(getReservationAtHour(slot))"
                >
                  <v-card-text class="pa-2">
                    <div class="font-weight-bold">
                      {{ getReservationAtHour(slot).startTime }} - {{ getReservationAtHour(slot).endTime }}
                    </div>
                    <v-chip
                      v-if="getReservationAtHour(slot).subject"
                      size="x-small"
                      color="primary"
                      variant="flat"
                      class="mb-1"
                    >
                      {{ getReservationAtHour(slot).subject.code
                          ? `${getReservationAtHour(slot).subject.code} - ${getReservationAtHour(slot).subject.name}`
                          : getReservationAtHour(slot).subject.name }}
                    </v-chip>
                    <div class="text-body-2">
                      {{ getReservationAtHour(slot).purpose || 'Bez opisa' }}
                    </div>
                    <div class="text-caption text-grey">
                      {{ getReservationAtHour(slot).user?.firstName }}
                      {{ getReservationAtHour(slot).user?.lastName }}
                    </div>
                  </v-card-text>
                </v-card>

                <!-- Prazan slot -->
                <div
                  v-else-if="!isHourPartOfReservation(slot)"
                  class="empty-slot text-grey"
                >
                  Slobodno
                </div>
              </div>
            </div>
          </div>
        </v-card-text>
      </v-card>
    </template>

    <!-- Učionica nije nađena -->
    <v-alert v-else type="error" variant="tonal">
      Učionica nije pronađena.
    </v-alert>

    <!-- Dialog za rezervaciju -->
    <ReservationDialog
      v-model="showReservationDialog"
      :classroom-id="classroomId"
      :reservation="editingReservation"
      @saved="onReservationSaved"
    />
  </div>
</template>

<script setup>
import { ref, onMounted, inject } from 'vue'
import { useRoute } from 'vue-router'
import api from '../services/api.js'
import { useAuthStore } from '../stores/auth.js'
import ReservationDialog from '../components/ReservationDialog.vue'

const route = useRoute()
const auth = useAuthStore()
const showSnackbar = inject('showSnackbar')

const classroomId = parseInt(route.params.id)
const classroom = ref(null)
const reservations = ref([])
const loading = ref(true)
const showReservationDialog = ref(false)
const editingReservation = ref(null)

// Današnji datum kao default
const today = new Date().toISOString().split('T')[0]
const selectedDate = ref(today)

// 30-minutni slotovi: minute od ponoći, 480=08:00 .. 1170=19:30 (svaki pokriva 30 min do 20:00=1200)
const slots = Array.from({ length: 24 }, (_, i) => 480 + i * 30)

// Formatiraj minute od ponoći u "HH:mm"
function formatSlot(min) {
  const h = Math.floor(min / 60)
  const m = min % 60
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`
}

// Navigacija po danima
function changeDay(direction) {
  const d = new Date(selectedDate.value + 'T00:00:00')
  d.setDate(d.getDate() + direction)
  const year = d.getFullYear()
  const month = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  selectedDate.value = `${year}-${month}-${day}`
  fetchReservations()
}

function goToday() {
  selectedDate.value = new Date().toISOString().split('T')[0]
  fetchReservations()
}

// Dohvati podatke o učionici
async function fetchClassroom() {
  try {
    const response = await api.get(`/classrooms/${classroomId}`)
    classroom.value = response.data
  } catch (err) {
    console.error('Greška pri dohvaćanju učionice:', err)
  }
}

// Dohvati rezervacije za odabrani datum
async function fetchReservations() {
  try {
    const response = await api.get(`/reservations/classroom/${classroomId}`, {
      params: { date: selectedDate.value }
    })
    reservations.value = response.data
  } catch (err) {
    console.error('Greška pri dohvaćanju rezervacija:', err)
  }
}

// Pretvori "HH:mm:ss" u minute od ponoći
function timeToMinutes(timeStr) {
  const parts = timeStr.split(':')
  return parseInt(parts[0]) * 60 + parseInt(parts[1])
}

// Rezervacija koja POČINJE u ovom 30-min slotu (za prikaz bloka)
function getReservationAtHour(slotStart) {
  return reservations.value.find(r => {
    const rStart = timeToMinutes(r.startTime)
    return rStart >= slotStart && rStart < slotStart + 30
  })
}

// Slot je dio neke rezervacije ALI ne počinje u njemu
function isHourPartOfReservation(slotStart) {
  return reservations.value.some(r => {
    const rStart = timeToMinutes(r.startTime)
    const rEnd = timeToMinutes(r.endTime)
    return rStart < slotStart + 30 && rEnd > slotStart && !(rStart >= slotStart && rStart < slotStart + 30)
  })
}

// Slot je rezerviran (bilo koji dio se preklapa)
function isHourReserved(slotStart) {
  return reservations.value.some(r => {
    const rStart = timeToMinutes(r.startTime)
    const rEnd = timeToMinutes(r.endTime)
    return rStart < slotStart + 30 && rEnd > slotStart
  })
}

// Formatiraj datum za prikaz
function formatDate(dateStr) {
  const date = new Date(dateStr + 'T00:00:00')
  return date.toLocaleDateString('hr-HR', {
    weekday: 'long',
    year: 'numeric',
    month: 'long',
    day: 'numeric'
  })
}

// Je li rezervacija već započela (start je prošao)
function hasStarted(r) {
  if (!r) return false
  const dateStr = (r.date || '').substring(0, 10)
  const timeStr = (r.startTime || '00:00').substring(0, 5)
  const start = new Date(`${dateStr}T${timeStr}:00`)
  return !isNaN(start) && start.getTime() <= Date.now()
}

// Može li korisnik uređivati rezervaciju (vlasnik ili admin, i nije još započela)
function canEditReservation(r) {
  return auth.isLoggedIn && (auth.isAdmin || r.userId === auth.user?.id) && !hasStarted(r)
}

// Klik na rezervaciju -> uredi (ako je vlasnik/admin)
function onReservationClick(reservation) {
  if (!reservation || !canEditReservation(reservation)) return
  editingReservation.value = reservation
  showReservationDialog.value = true
}

// Otvori dialog za novu rezervaciju
function openCreate() {
  editingReservation.value = null
  showReservationDialog.value = true
}

function onReservationSaved() {
  editingReservation.value = null
  fetchReservations()
}

onMounted(async () => {
  await fetchClassroom()
  await fetchReservations()
  loading.value = false
})
</script>

<style scoped>
.schedule-container {
  border: 1px solid #e0e0e0;
  border-radius: 8px;
  overflow: hidden;
}

.time-slot {
  display: flex;
  align-items: stretch;
  min-height: 24px;
  border-bottom: 1px solid #e0e0e0;
}

.time-slot:last-child {
  border-bottom: none;
}

.time-slot.is-reserved {
  background-color: #e8eaf6;
}

/* Polusatni redovi - lakši prikaz i tanja gornja linija */
.time-slot.slot-half {
  border-top: 1px dashed #ececec;
}

.time-label {
  width: 80px;
  min-width: 80px;
  padding: 4px 12px;
  font-weight: 500;
  color: #666;
  border-right: 1px solid #e0e0e0;
  display: flex;
  align-items: center;
}

.time-slot.slot-half .time-label {
  color: #bbb;
  font-weight: 400;
  font-size: 0.8rem;
}

.time-content {
  flex: 1;
  padding: 4px 8px;
  display: flex;
  align-items: center;
}

.reservation-block {
  width: 100%;
}

.empty-slot {
  font-size: 0.875rem;
}
</style>
