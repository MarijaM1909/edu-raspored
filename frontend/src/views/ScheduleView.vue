<template>
  <div>
    <!-- Zaglavlje za goste: nemaju globalnu traku ni bočni izbornik -->
    <div v-if="!auth.isLoggedIn" class="d-flex align-center mb-4 ga-2">
      <v-icon icon="mdi-school" color="primary" size="28" />
      <span
        class="text-h6 font-weight-bold"
        style="cursor: pointer"
        @click="$router.push('/')"
      >
        EduRaspored
      </span>
      <v-spacer />
      <v-btn to="/login" color="primary" variant="tonal" prepend-icon="mdi-login">
        Prijava
      </v-btn>
    </div>

    <!-- Naslov za prijavljene -->
    <h1 v-else-if="!hideTitle" class="text-h4 mb-4">
      <v-icon icon="mdi-timetable" class="mr-2" />
      Raspored
    </h1>

    <!-- Kontrole -->
    <v-card class="mb-4">
      <v-card-text>
        <v-row align="center">
          <!-- Prikaz: dnevni / tjedni -->
          <v-col cols="12" sm="auto">
            <v-btn-toggle v-model="viewMode" mandatory color="primary" density="comfortable">
              <v-btn value="daily" prepend-icon="mdi-calendar-today">Dnevni</v-btn>
              <v-btn value="weekly" prepend-icon="mdi-calendar-week">Tjedni</v-btn>
            </v-btn-toggle>
          </v-col>

          <!-- Odabir učionice za tjedni prikaz -->
          <v-col v-if="viewMode === 'weekly'" cols="12" sm="3">
            <v-select
              v-model="selectedClassroomId"
              :items="classroomOptions"
              item-title="name"
              item-value="id"
              label="Učionica"
              prepend-inner-icon="mdi-door"
              density="compact"
              hide-details
              @update:model-value="fetchData"
            />
          </v-col>

          <!-- Kiosk gumb -->
          <v-col cols="auto">
            <v-btn
              variant="tonal"
              color="secondary"
              prepend-icon="mdi-monitor"
              size="small"
              @click="toggleKiosk"
            >
              Kiosk
            </v-btn>
          </v-col>

          <!-- Navigacija po datumu -->
          <v-col cols="12" sm="auto" class="d-flex align-center ga-2">
            <v-btn icon="mdi-chevron-left" variant="tonal" size="small" @click="navigate(-1)" />

            <v-menu v-model="datePickerOpen" :close-on-content-click="false" location="bottom center">
              <template #activator="{ props }">
                <v-btn
                  variant="tonal"
                  size="small"
                  prepend-icon="mdi-calendar"
                  class="text-none"
                  v-bind="props"
                >
                  {{ dateLabel }}
                </v-btn>
              </template>
              <v-date-picker
                :model-value="pickerDate"
                show-adjacent-months
                hide-header
                @update:model-value="onDatePick"
              />
            </v-menu>

            <v-btn icon="mdi-chevron-right" variant="tonal" size="small" @click="navigate(1)" />
          </v-col>
        </v-row>
      </v-card-text>
    </v-card>

    <!-- Loading -->
    <div v-if="loading" class="text-center py-8">
      <v-progress-circular indeterminate color="primary" size="60" />
    </div>

    <!-- DNEVNI RASPORED - sati × učionice -->
    <v-card v-else-if="viewMode === 'daily'" class="schedule-card">
      <div class="schedule-wrapper">
        <table class="schedule-table">
          <thead>
            <tr>
              <th class="time-header">Sat</th>
              <th
                v-for="room in classrooms"
                :key="room.id"
                class="room-header"
              >
                <div class="font-weight-bold">{{ room.name }}</div>
              </th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="slot in slots" :key="slot">
              <td class="time-cell" :class="{ 'slot-half': slot % 60 !== 0 }">{{ formatSlot(slot) }}</td>
              <template v-for="room in classrooms" :key="room.id">
                <td
                  v-if="!isDailyContinuation(slot, room.id)"
                  :rowspan="getRowspan(slot, room.id, 'daily')"
                  class="slot-cell"
                  :class="getDailyCellClass(slot, room.id)"
                  @click="onCellClick(slot, room.id, selectedDate)"
                >
                  <div
                    v-if="getDailyReservationStart(slot, room.id)"
                    class="reservation-chip"
                  >
                    <div class="reservation-time">
                      {{ formatTime(getDailyReservationStart(slot, room.id).startTime) }}
                      -
                      {{ formatTime(getDailyReservationStart(slot, room.id).endTime) }}
                    </div>
                    <div class="reservation-purpose">
                      {{ getDailyReservationStart(slot, room.id).purpose || 'Rezervirano' }}
                    </div>
                    <div class="reservation-user">
                      {{ getDailyReservationStart(slot, room.id).user?.firstName }}
                      {{ getDailyReservationStart(slot, room.id).user?.lastName }}
                    </div>
                  </div>

                  <div v-else class="free-slot">
                    <v-icon v-if="auth.isLoggedIn" icon="mdi-plus" size="small" color="grey-lighten-1" />
                  </div>
                </td>
              </template>
            </tr>
          </tbody>
        </table>
      </div>

    </v-card>

    <!-- TJEDNI RASPORED - sati × dani tjedna -->
    <v-card v-else class="schedule-card">
      <v-card-title v-if="selectedClassroomId !== 0 && selectedClassroom" class="pb-0">
        <v-icon icon="mdi-door" class="mr-2" color="primary" />
        {{ selectedClassroom.name }}
      </v-card-title>
      <v-card-title v-else-if="selectedClassroomId === 0" class="pb-0">
        <v-icon icon="mdi-door-open" class="mr-2" color="primary" />
        Sve učionice
      </v-card-title>

      <!-- Jedna učionica - rowspan -->
      <div v-if="selectedClassroomId !== 0" class="schedule-wrapper">
        <table class="schedule-table">
          <thead>
            <tr>
              <th class="time-header">Sat</th>
              <th
                v-for="day in weekDays"
                :key="day.date"
                class="day-header"
                :class="{ 'today-header': day.isToday, 'weekend-header': day.isWeekend }"
              >
                <div class="font-weight-bold">{{ day.label }}</div>
                <div class="text-caption">{{ day.dateFormatted }}</div>
              </th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="slot in slots" :key="slot">
              <td class="time-cell" :class="{ 'slot-half': slot % 60 !== 0 }">{{ formatSlot(slot) }}</td>
              <template v-for="day in weekDays" :key="day.date">
                <td
                  v-if="!isWeeklyContinuation(slot, day.date)"
                  :rowspan="getRowspan(slot, day.date, 'weekly')"
                  class="slot-cell"
                  :class="[getWeeklyCellClass(slot, day.date), { 'weekend-cell': day.isWeekend }]"
                  @click="onCellClick(slot, selectedClassroomId, day.date)"
                >
                  <div
                    v-if="getWeeklyReservationStart(slot, day.date)"
                    class="reservation-chip"
                  >
                    <div class="reservation-time">
                      {{ formatTime(getWeeklyReservationStart(slot, day.date).startTime) }}
                      -
                      {{ formatTime(getWeeklyReservationStart(slot, day.date).endTime) }}
                    </div>
                    <div class="reservation-purpose">
                      {{ getWeeklyReservationStart(slot, day.date).purpose || 'Rezervirano' }}
                    </div>
                    <div class="reservation-user">
                      {{ getWeeklyReservationStart(slot, day.date).user?.firstName }}
                      {{ getWeeklyReservationStart(slot, day.date).user?.lastName }}
                    </div>
                  </div>

                  <div v-else class="free-slot">
                    <v-icon v-if="auth.isLoggedIn" icon="mdi-plus" size="small" color="grey-lighten-1" />
                  </div>
                </td>
              </template>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Sve učionice - connected blocks -->
      <div v-else class="schedule-wrapper">
        <table class="schedule-table">
          <thead>
            <tr>
              <th class="time-header">Sat</th>
              <th
                v-for="day in weekDays"
                :key="day.date"
                class="day-header"
                :class="{ 'today-header': day.isToday, 'weekend-header': day.isWeekend }"
              >
                <div class="font-weight-bold">{{ day.label }}</div>
                <div class="text-caption">{{ day.dateFormatted }}</div>
              </th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(hour, idx) in hours" :key="hour" class="all-hour-row">
              <td class="time-cell">{{ formatHour(hour) }}</td>
              <template v-if="idx === 0">
                <td
                  v-for="day in weekDays"
                  :key="day.date"
                  :rowspan="hours.length"
                  class="all-day-cell"
                  :class="{ 'weekend-cell': day.isWeekend }"
                >
                  <div class="all-day-container">
                    <div
                      v-for="h in hours.slice(1)"
                      :key="'line-'+h"
                      class="all-day-hour-line"
                      :style="{ top: `${(h - 8) * HOUR_HEIGHT}px` }"
                    />
                    <div
                      v-for="r in allDayLayouts[day.date]?.reservations || []"
                      :key="r.id"
                      class="all-day-res"
                      :style="getAllResStyle(r, allDayLayouts[day.date])"
                    >
                      <div class="all-day-res-room">{{ classroomName(r.classroomId) }}</div>
                      <div class="all-day-res-time">{{ formatTime(r.startTime) }}-{{ formatTime(r.endTime) }}</div>
                      <div class="all-day-res-purpose">{{ r.purpose || '' }}</div>
                    </div>
                  </div>
                </td>
              </template>
            </tr>
          </tbody>
        </table>
      </div>

      <v-card-text v-if="auth.isLoggedIn && selectedClassroomId !== 0" class="pt-2 text-caption text-grey">
        <v-icon icon="mdi-information" size="small" /> Kliknite na slobodan termin za rezervaciju
      </v-card-text>
    </v-card>

    <!-- Dialog za rezervaciju -->
    <ReservationDialog
      v-model="showReservationDialog"
      :classroom-id="reservationClassroomId"
      :initial-date="reservationDate"
      :initial-start-time="reservationStartTime"
      :reservation="editingReservation"
      @saved="onReservationSaved"
    />

    <!-- KIOSK OVERLAY -->
    <Teleport to="body">
      <div v-if="kioskMode" class="kiosk-overlay">
        <!-- Kiosk zaglavlje -->
        <div class="kiosk-header">
          <div class="kiosk-title">
            <v-icon icon="mdi-school" size="28" class="mr-2" />
            EduRaspored
          </div>
          <div v-if="viewMode === 'weekly' && selectedClassroomId !== 0 && selectedClassroom" class="kiosk-classroom">
            {{ selectedClassroom.name }}
          </div>
          <div v-else-if="viewMode === 'weekly' && selectedClassroomId === 0" class="kiosk-classroom">
            Sve učionice
          </div>
          <div class="kiosk-date">
            {{ kioskDateLabel }}
          </div>
          <div class="kiosk-time">
            {{ currentTime }}
          </div>
          <v-btn
            icon="mdi-close"
            variant="text"
            color="white"
            size="small"
            class="kiosk-close"
            @click="toggleKiosk"
          />
        </div>

        <!-- Kiosk tablica - DNEVNI -->
        <div v-if="viewMode === 'daily'" class="kiosk-body">
          <table class="kiosk-table">
            <thead>
              <tr>
                <th class="kiosk-time-header">Sat</th>
                <th
                  v-for="room in classrooms"
                  :key="room.id"
                  class="kiosk-room-header"
                >
                  <div>{{ room.name }}</div>
                </th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="slot in slots"
                :key="slot"
                :class="{ 'kiosk-current-hour': isCurrentSlot(slot) }"
              >
                <td class="kiosk-time-cell" :class="{ 'slot-half': slot % 60 !== 0 }">
                  {{ formatSlot(slot) }}
                  <div v-if="isCurrentSlot(slot)" class="kiosk-now-badge">SADA</div>
                </td>
                <template v-for="room in classrooms" :key="room.id">
                  <td
                    v-if="!isDailyContinuation(slot, room.id)"
                    :rowspan="getRowspan(slot, room.id, 'daily')"
                    class="kiosk-slot"
                    :class="{ 'kiosk-occupied': isDailySlotOccupied(slot, room.id) }"
                  >
                    <div v-if="getDailyReservationStart(slot, room.id)" class="kiosk-reservation">
                      <div class="kiosk-res-time">
                        {{ formatTime(getDailyReservationStart(slot, room.id).startTime) }}
                        -
                        {{ formatTime(getDailyReservationStart(slot, room.id).endTime) }}
                      </div>
                      <div class="kiosk-res-purpose">
                        {{ getDailyReservationStart(slot, room.id).purpose || 'Rezervirano' }}
                      </div>
                    </div>
                  </td>
                </template>
              </tr>
            </tbody>
          </table>
        </div>

        <!-- Kiosk tablica - TJEDNI, jedna učionica -->
        <div v-else-if="selectedClassroomId !== 0" class="kiosk-body">
          <table class="kiosk-table">
            <thead>
              <tr>
                <th class="kiosk-time-header">Sat</th>
                <th
                  v-for="day in weekDays"
                  :key="day.date"
                  class="kiosk-room-header"
                  :class="{ 'kiosk-today-header': day.isToday, 'kiosk-weekend-header': day.isWeekend }"
                >
                  <div>{{ day.label }}</div>
                  <div class="kiosk-building">{{ day.dateFormatted }}</div>
                </th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="slot in slots"
                :key="slot"
                :class="{ 'kiosk-current-hour': isCurrentSlot(slot) }"
              >
                <td class="kiosk-time-cell" :class="{ 'slot-half': slot % 60 !== 0 }">
                  {{ formatSlot(slot) }}
                  <div v-if="isCurrentSlot(slot)" class="kiosk-now-badge">SADA</div>
                </td>
                <template v-for="day in weekDays" :key="day.date">
                  <td
                    v-if="!isWeeklyContinuation(slot, day.date)"
                    :rowspan="getRowspan(slot, day.date, 'weekly')"
                    class="kiosk-slot"
                    :class="{
                      'kiosk-occupied': isWeeklySlotOccupied(slot, day.date),
                      'kiosk-weekend-cell': day.isWeekend,
                      'kiosk-today-cell': day.isToday
                    }"
                  >
                    <div v-if="getWeeklyReservationStart(slot, day.date)" class="kiosk-reservation">
                      <div class="kiosk-res-time">
                        {{ formatTime(getWeeklyReservationStart(slot, day.date).startTime) }}
                        -
                        {{ formatTime(getWeeklyReservationStart(slot, day.date).endTime) }}
                      </div>
                      <div class="kiosk-res-purpose">
                        {{ getWeeklyReservationStart(slot, day.date).purpose || 'Rezervirano' }}
                      </div>
                    </div>
                  </td>
                </template>
              </tr>
            </tbody>
          </table>
        </div>

        <!-- Kiosk tablica - TJEDNI, sve učionice -->
        <div v-else class="kiosk-body">
          <table class="kiosk-table">
            <thead>
              <tr>
                <th class="kiosk-time-header">Sat</th>
                <th
                  v-for="day in weekDays"
                  :key="day.date"
                  class="kiosk-room-header"
                  :class="{ 'kiosk-today-header': day.isToday, 'kiosk-weekend-header': day.isWeekend }"
                >
                  <div>{{ day.label }}</div>
                  <div class="kiosk-building">{{ day.dateFormatted }}</div>
                </th>
              </tr>
            </thead>
            <tbody>
              <tr
                v-for="(hour, idx) in hours"
                :key="hour"
                class="all-hour-row"
                :class="{ 'kiosk-current-hour': isCurrentHour(hour) }"
              >
                <td class="kiosk-time-cell">
                  {{ formatHour(hour) }}
                  <div v-if="isCurrentHour(hour)" class="kiosk-now-badge">SADA</div>
                </td>
                <template v-if="idx === 0">
                  <td
                    v-for="day in weekDays"
                    :key="day.date"
                    :rowspan="hours.length"
                    class="kiosk-all-day-cell"
                    :class="{
                      'kiosk-weekend-cell': day.isWeekend,
                      'kiosk-today-cell': day.isToday
                    }"
                  >
                    <div class="all-day-container kiosk-day-container">
                      <div
                        v-for="h in hours.slice(1)"
                        :key="'line-'+h"
                        class="all-day-hour-line kiosk-hour-line"
                        :style="{ top: `${(h - 8) * HOUR_HEIGHT}px` }"
                      />
                      <div
                        v-for="r in allDayLayouts[day.date]?.reservations || []"
                        :key="r.id"
                        class="all-day-res kiosk-day-res"
                        :style="getAllResStyle(r, allDayLayouts[day.date])"
                      >
                        <div class="all-day-res-room">{{ classroomName(r.classroomId) }}</div>
                        <div class="all-day-res-time">{{ formatTime(r.startTime) }}-{{ formatTime(r.endTime) }}</div>
                        <div class="all-day-res-purpose">{{ r.purpose || '' }}</div>
                      </div>
                    </div>
                  </td>
                </template>
              </tr>
            </tbody>
          </table>
        </div>

        <!-- Kiosk footer -->
        <div class="kiosk-footer">
          F11 ili Escape za izlaz iz kiosk načina
        </div>
      </div>
    </Teleport>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted, watch, inject } from 'vue'
import api from '../services/api.js'
import { useAuthStore } from '../stores/auth.js'
import ReservationDialog from '../components/ReservationDialog.vue'

// Kad je raspored ugniježđen na početnoj, naslov je suvišan
defineProps({
  hideTitle: { type: Boolean, default: false }
})

const auth = useAuthStore()
const showSnackbar = inject('showSnackbar')

// Stanje
const viewMode = ref('daily')
const loading = ref(true)
const classrooms = ref([])
const reservations = ref([])
const selectedClassroomId = ref(null)
const showReservationDialog = ref(false)
const datePickerOpen = ref(false)

// Kiosk
const kioskMode = ref(false)
const currentTime = ref('')
let kioskInterval = null
let clockInterval = null

// Za predpopunjavanje dijaloga
const reservationClassroomId = ref(null)
const reservationDate = ref(null)
const reservationStartTime = ref(null)
const editingReservation = ref(null)

// Datumi
const today = new Date()
const selectedDate = ref(formatDateISO(today))
const weekStart = ref(getMonday(today))

// Sati od 8 do 20 (koristi se za "Sve učionice" prikaz - apsolutno pozicioniranje)
const hours = Array.from({ length: 13 }, (_, i) => i + 8)

// Trajanje jednog slota u minutama (15 = četvrtsatni raster)
const SLOT_MIN = 15
// Slotovi: minute od ponoći, 480=08:00 .. 1185=19:45 (svaki pokriva SLOT_MIN do 20:00=1200)
const slots = Array.from({ length: (1200 - 480) / SLOT_MIN }, (_, i) => 480 + i * SLOT_MIN)

// Dani u tjednu za weekly view
const weekDays = computed(() => {
  const days = []
  const dayNames = ['Ponedjeljak', 'Utorak', 'Srijeda', 'Četvrtak', 'Petak', 'Subota', 'Nedjelja']
  const start = new Date(weekStart.value)
  for (let i = 0; i < 7; i++) {
    const d = new Date(start)
    d.setDate(start.getDate() + i)
    const dateStr = formatDateISO(d)
    days.push({
      label: dayNames[i],
      date: dateStr,
      dateFormatted: d.toLocaleDateString('hr-HR', { day: 'numeric', month: 'numeric' }),
      isToday: dateStr === formatDateISO(today),
      isWeekend: i >= 5
    })
  }
  return days
})

// Opcije za select (sa "Sve učionice" na vrhu)
const classroomOptions = computed(() => [
  { id: 0, name: 'Sve učionice' },
  ...classrooms.value
])

// Odabrana učionica objekt
const selectedClassroom = computed(() => {
  return classrooms.value.find(c => c.id === selectedClassroomId.value)
})

// Naziv učionice po ID-u
function classroomName(classroomId) {
  return classrooms.value.find(c => c.id === classroomId)?.name || ''
}

// Label za prikaz datuma/tjedna
const dateLabel = computed(() => {
  if (viewMode.value === 'daily') {
    const d = new Date(selectedDate.value + 'T00:00:00')
    return d.toLocaleDateString('hr-HR', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric'
    })
  } else {
    const start = weekDays.value[0]
    const end = weekDays.value[6]
    return `${start.dateFormatted} - ${end.dateFormatted}`
  }
})

// --- Pomoćne funkcije za datume ---

function formatDateISO(d) {
  const year = d.getFullYear()
  const month = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function getMonday(d) {
  const date = new Date(d)
  const dayOfWeek = date.getDay()
  const diff = date.getDate() - dayOfWeek + (dayOfWeek === 0 ? -6 : 1)
  date.setDate(diff)
  return formatDateISO(date)
}

function formatHour(h) {
  return `${h.toString().padStart(2, '0')}:00`
}

// Formatiraj minute od ponoći u "HH:mm"
function formatSlot(min) {
  const h = Math.floor(min / 60)
  const m = min % 60
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`
}

function formatTime(timeStr) {
  if (!timeStr) return ''
  // Backend vraca "HH:mm:ss", prikazujemo "HH:mm"
  return timeStr.substring(0, 5)
}

// Pretvori "HH:mm" ili "HH:mm:ss" u ukupne minute od ponoći
function timeToMinutes(timeStr) {
  const parts = timeStr.split(':')
  return parseInt(parts[0]) * 60 + parseInt(parts[1])
}

// Provjeri da li rezervacija POČINJE u ovom slotu (za prikaz chipa)
// Slot = [slotStart, slotStart+SLOT_MIN) u minutama od ponoći.
function reservationStartsInSlot(r, slotStart) {
  const s = timeToMinutes(r.startTime)
  return s >= slotStart && s < slotStart + SLOT_MIN
}

// Provjeri da li rezervacija pokriva slot (bilo koji dio preklapa)
function reservationCoversSlot(r, slotStart) {
  const s = timeToMinutes(r.startTime)
  const e = timeToMinutes(r.endTime)
  return s < slotStart + SLOT_MIN && e > slotStart
}

// Je li trenutni slot (za kiosk isticanje)
function isCurrentSlot(slotStart) {
  const now = new Date()
  const cur = now.getHours() * 60 + now.getMinutes()
  return cur >= slotStart && cur < slotStart + SLOT_MIN
}

// --- Navigacija ---

function navigate(direction) {
  if (viewMode.value === 'daily') {
    const d = new Date(selectedDate.value + 'T00:00:00')
    d.setDate(d.getDate() + direction)
    selectedDate.value = formatDateISO(d)
  } else {
    const d = new Date(weekStart.value + 'T00:00:00')
    d.setDate(d.getDate() + direction * 7)
    weekStart.value = formatDateISO(d)
  }
}

// Datum koji prikazuje date picker (dnevni: odabrani dan, tjedni: početak tjedna)
const pickerDate = computed(() => {
  const base = viewMode.value === 'daily' ? selectedDate.value : weekStart.value
  return new Date(base + 'T00:00:00')
})

// Odabir datuma iz date pickera
function onDatePick(val) {
  if (!val) return
  const d = Array.isArray(val) ? val[0] : val
  if (viewMode.value === 'daily') {
    selectedDate.value = formatDateISO(d)
  } else {
    weekStart.value = getMonday(d)
  }
  datePickerOpen.value = false
}

// --- Dnevni prikaz: helper funkcije ---

function getDailyReservationStart(slotStart, classroomId) {
  return reservations.value.find(r => {
    if (r.classroomId !== classroomId) return false
    if (r.status === 'cancelled') return false
    return reservationStartsInSlot(r, slotStart)
  })
}

function isDailySlotOccupied(slotStart, classroomId) {
  return reservations.value.some(r => {
    if (r.classroomId !== classroomId) return false
    if (r.status === 'cancelled') return false
    return reservationCoversSlot(r, slotStart)
  })
}

function isDailyContinuation(slotStart, classroomId) {
  return isDailySlotOccupied(slotStart, classroomId) && !getDailyReservationStart(slotStart, classroomId)
}

function getDailyCellClass(slotStart, classroomId) {
  if (isDailySlotOccupied(slotStart, classroomId)) return 'occupied'
  return 'available'
}

// --- Tjedni prikaz: helper funkcije ---

function getWeeklyReservationStart(slotStart, dateStr) {
  return reservations.value.find(r => {
    if (r.status === 'cancelled') return false
    const rDate = r.date.substring(0, 10)
    if (rDate !== dateStr) return false
    return reservationStartsInSlot(r, slotStart)
  })
}

function isWeeklySlotOccupied(slotStart, dateStr) {
  return reservations.value.some(r => {
    if (r.status === 'cancelled') return false
    const rDate = r.date.substring(0, 10)
    if (rDate !== dateStr) return false
    return reservationCoversSlot(r, slotStart)
  })
}

function isWeeklyContinuation(slotStart, dateStr) {
  return isWeeklySlotOccupied(slotStart, dateStr) && !getWeeklyReservationStart(slotStart, dateStr)
}

function getWeeklyCellClass(slotStart, dateStr) {
  if (isWeeklySlotOccupied(slotStart, dateStr)) return 'occupied'
  return 'available'
}

// --- Tjedni prikaz "Sve učionice": connected blocks ---

const HOUR_HEIGHT = 52

function getDayReservations(dateStr) {
  return reservations.value
    .filter(r => {
      if (r.status === 'cancelled') return false
      return r.date.substring(0, 10) === dateStr
    })
    .sort((a, b) => timeToMinutes(a.startTime) - timeToMinutes(b.startTime))
}

function computeDayLayout(dateStr) {
  const dayRes = getDayReservations(dateStr)
  const colEnds = []
  const resCol = new Map()

  for (const r of dayRes) {
    const rStart = timeToMinutes(r.startTime)
    let placed = false
    for (let col = 0; col < colEnds.length; col++) {
      if (colEnds[col] <= rStart) {
        colEnds[col] = timeToMinutes(r.endTime)
        resCol.set(r.id, col)
        placed = true
        break
      }
    }
    if (!placed) {
      resCol.set(r.id, colEnds.length)
      colEnds.push(timeToMinutes(r.endTime))
    }
  }

  return {
    reservations: dayRes,
    colMap: resCol,
    totalCols: Math.max(colEnds.length, 1)
  }
}

const allDayLayouts = computed(() => {
  if (viewMode.value !== 'weekly' || selectedClassroomId.value !== 0) return {}
  const layouts = {}
  for (const day of weekDays.value) {
    layouts[day.date] = computeDayLayout(day.date)
  }
  return layouts
})

function getAllResStyle(r, layout) {
  const startMin = timeToMinutes(r.startTime)
  const endMin = timeToMinutes(r.endTime)
  const top = (startMin - 8 * 60) / 60 * HOUR_HEIGHT
  const height = (endMin - startMin) / 60 * HOUR_HEIGHT
  const col = layout.colMap.get(r.id) || 0
  const totalCols = layout.totalCols
  const widthPct = 100 / totalCols
  const leftPct = col * widthPct

  return {
    top: `${top}px`,
    height: `${height - 2}px`,
    left: `calc(${leftPct}% + 1px)`,
    width: `calc(${widthPct}% - 2px)`
  }
}

// --- Zajednička funkcija za rowspan ---

function getRowspan(slotStart, idOrDate, mode) {
  const r = mode === 'daily'
    ? getDailyReservationStart(slotStart, idOrDate)
    : getWeeklyReservationStart(slotStart, idOrDate)
  if (!r) return 1

  const rStart = timeToMinutes(r.startTime)
  const rEnd = timeToMinutes(r.endTime)
  let count = 0
  for (let m = slotStart; m < 1200; m += SLOT_MIN) {
    if (rStart < m + SLOT_MIN && rEnd > m) count++
    else break
  }
  return Math.max(count, 1)
}

// --- Klik na ćeliju ---

function onCellClick(slotStart, classroomId, dateStr) {
  if (!auth.isLoggedIn) return

  const date = dateStr || selectedDate.value
  const occupied = viewMode.value === 'daily'
    ? isDailySlotOccupied(slotStart, classroomId)
    : isWeeklySlotOccupied(slotStart, date)

  if (occupied) {
    // Klik na postojeću rezervaciju -> uredi (vlasnik ili admin)
    const res = viewMode.value === 'daily'
      ? getDailyReservationStart(slotStart, classroomId)
      : getWeeklyReservationStart(slotStart, date)
    if (res && canEditReservation(res)) {
      editingReservation.value = res
      showReservationDialog.value = true
    }
    return
  }

  // Prazan slot -> nova rezervacija
  editingReservation.value = null
  reservationClassroomId.value = classroomId
  reservationDate.value = date
  reservationStartTime.value = formatSlot(slotStart)
  showReservationDialog.value = true
}

// Je li rezervacija već započela (start je prošao)
function hasStarted(r) {
  if (!r) return false
  const dateStr = (r.date || '').substring(0, 10)
  const timeStr = (r.startTime || '00:00').substring(0, 5)
  const start = new Date(`${dateStr}T${timeStr}:00`)
  return !isNaN(start) && start.getTime() <= Date.now()
}

// Može li trenutni korisnik uređivati rezervaciju (vlasnik ili admin, i nije još započela)
function canEditReservation(r) {
  return auth.isLoggedIn && (auth.isAdmin || r.userId === auth.user?.id) && !hasStarted(r)
}

// --- Dohvat podataka ---

async function fetchClassrooms() {
  try {
    const res = await api.get('/classrooms')
    classrooms.value = res.data
    // Postavi prvu učionicu za tjedni prikaz
    if (!selectedClassroomId.value && classrooms.value.length > 0) {
      selectedClassroomId.value = classrooms.value[0].id
    }
  } catch (err) {
    console.error('Greška pri dohvaćanju učionica:', err)
  }
}

async function fetchData() {
  loading.value = true
  try {
    let params = {}

    if (viewMode.value === 'daily') {
      // Dohvati sve rezervacije za odabrani datum
      params.date = selectedDate.value
    } else {
      // Dohvati rezervacije za cijeli tjedan
      if (selectedClassroomId.value === null) return
      const endDate = new Date(weekStart.value + 'T00:00:00')
      endDate.setDate(endDate.getDate() + 6)
      if (selectedClassroomId.value !== 0) {
        params.classroomId = selectedClassroomId.value
      }
      params.dateFrom = weekStart.value
      params.dateTo = formatDateISO(endDate)
    }

    const res = await api.get('/reservations', { params })
    reservations.value = res.data
  } catch (err) {
    console.error('Greška pri dohvaćanju rezervacija:', err)
  } finally {
    loading.value = false
  }
}

function onReservationSaved() {
  editingReservation.value = null
  fetchData()
}

// --- Kiosk način rada ---

const kioskDateLabel = computed(() => {
  if (viewMode.value === 'weekly') {
    const start = weekDays.value[0]
    const end = weekDays.value[6]
    return `${start.dateFormatted} - ${end.dateFormatted}`
  }
  const d = new Date()
  return d.toLocaleDateString('hr-HR', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  })
})

function updateClock() {
  const now = new Date()
  currentTime.value = now.toLocaleTimeString('hr-HR', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit'
  })
}

function isCurrentHour(hour) {
  const now = new Date()
  return now.getHours() === hour
}

function toggleKiosk() {
  kioskMode.value = !kioskMode.value

  if (kioskMode.value) {
    // Postavi današnji datum / trenutni tjedan
    const now = new Date()
    selectedDate.value = formatDateISO(now)
    weekStart.value = getMonday(now)
    fetchData()

    // Fullscreen
    document.documentElement.requestFullscreen().catch(() => {})

    // Pokreni sat i auto-refresh
    updateClock()
    clockInterval = setInterval(updateClock, 1000)
    kioskInterval = setInterval(() => {
      const now = new Date()
      selectedDate.value = formatDateISO(now)
      weekStart.value = getMonday(now)
      fetchData()
    }, 60000)
  } else {
    // Izađi iz fullscreena
    if (document.fullscreenElement) {
      document.exitFullscreen().catch(() => {})
    }
    clearInterval(clockInterval)
    clearInterval(kioskInterval)
  }
}

function handleKeydown(e) {
  if (e.key === 'F11') {
    e.preventDefault()
    toggleKiosk()
  }
  if (e.key === 'Escape' && kioskMode.value) {
    kioskMode.value = false
    clearInterval(clockInterval)
    clearInterval(kioskInterval)
  }
}

function handleFullscreenChange() {
  // Ako korisnik izađe iz fullscreena nativno, ugasi kiosk
  if (!document.fullscreenElement && kioskMode.value) {
    kioskMode.value = false
    clearInterval(clockInterval)
    clearInterval(kioskInterval)
  }
}

// Kad se promijeni datum ili viewMode, dohvati podatke
watch([selectedDate, weekStart, viewMode], () => {
  fetchData()
})

onMounted(async () => {
  await fetchClassrooms()
  await fetchData()
  document.addEventListener('keydown', handleKeydown)
  document.addEventListener('fullscreenchange', handleFullscreenChange)
})

onUnmounted(() => {
  document.removeEventListener('keydown', handleKeydown)
  document.removeEventListener('fullscreenchange', handleFullscreenChange)
  clearInterval(clockInterval)
  clearInterval(kioskInterval)
})
</script>

<style scoped>
.schedule-card {
  overflow: hidden;
}

.schedule-wrapper {
  overflow-x: auto;
}

.schedule-table {
  width: 100%;
  border-collapse: collapse;
  min-width: 600px;
}

.schedule-table th,
.schedule-table td {
  border: 1px solid #e0e0e0;
  text-align: center;
  vertical-align: top;
}

.time-header {
  width: 70px;
  min-width: 70px;
  padding: 10px 6px;
  background: #f5f5f5;
  position: sticky;
  left: 0;
  z-index: 2;
}

.room-header,
.day-header {
  padding: 8px 4px;
  background: #f5f5f5;
  min-width: 120px;
}

.today-header {
  background: #e8eaf6 !important;
  border-bottom: 2px solid #3f51b5;
}

.weekend-header {
  background: #fff3e0 !important;
  color: #e65100;
}

.weekend-cell {
  background: #fffde7;
}

.weekend-cell.occupied {
  background: #ffe0b2;
}

.weekend-cell.available:hover {
  background: #fff8e1;
}

.time-cell {
  padding: 8px 6px;
  font-weight: 500;
  color: #666;
  background: #fafafa;
  position: sticky;
  left: 0;
  z-index: 1;
  white-space: nowrap;
}

.slot-cell {
  padding: 2px;
  height: 30px;
  position: relative;
  transition: background 0.15s;
}

/* Polusatni redovi - lakši prikaz i tanja gornja linija */
.time-cell.slot-half {
  color: #bbb;
  font-weight: 400;
  font-size: 0.7rem;
  border-top: 1px dashed #ececec;
}

.slot-cell.available {
  cursor: pointer;
}

.slot-cell.available:hover {
  background: #e3f2fd;
}

.slot-cell.occupied {
  background: #e8eaf6;
  cursor: default;
}

.reservation-chip {
  position: absolute;
  top: 2px;
  left: 2px;
  right: 2px;
  bottom: 2px;
  background: #3f51b5;
  color: white;
  border-radius: 6px;
  padding: 4px 6px;
  font-size: 0.75rem;
  line-height: 1.3;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  text-align: center;
  overflow: hidden;
}

.reservation-time {
  font-weight: 600;
  font-size: 0.7rem;
}

.reservation-purpose {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 110px;
}

.reservation-user {
  font-size: 0.6rem;
  opacity: 0.8;
}

.free-slot {
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  opacity: 0;
  transition: opacity 0.15s;
}

.slot-cell.available:hover .free-slot {
  opacity: 1;
}

/* === SVE UČIONICE TJEDNI === */

.all-hour-row {
  height: 52px;
}

.all-day-cell {
  padding: 0 !important;
  vertical-align: top;
  min-width: 120px;
}

.all-day-container {
  position: relative;
  height: 676px; /* 13 * 52 */
}

.all-day-hour-line {
  position: absolute;
  left: 0;
  right: 0;
  border-top: 1px solid #e0e0e0;
  pointer-events: none;
}

.all-day-res {
  position: absolute;
  background: #3f51b5;
  color: white;
  border-radius: 4px;
  padding: 3px 4px;
  overflow: hidden;
  box-sizing: border-box;
  font-size: 0.65rem;
  line-height: 1.2;
  display: flex;
  flex-direction: column;
  justify-content: center;
}

.all-day-res-room {
  font-weight: 700;
  font-size: 0.7rem;
}

.all-day-res-time {
  opacity: 0.85;
  font-size: 0.6rem;
}

.all-day-res-purpose {
  opacity: 0.75;
  font-size: 0.6rem;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

/* === KIOSK NAČIN === */

.kiosk-overlay {
  position: fixed;
  top: 0;
  left: 0;
  width: 100vw;
  height: 100vh;
  background: #1a1a2e;
  z-index: 10000;
  display: flex;
  flex-direction: column;
  color: white;
}

.kiosk-header {
  display: flex;
  align-items: center;
  padding: 12px 24px;
  background: #16213e;
  border-bottom: 2px solid #3f51b5;
  flex-shrink: 0;
}

.kiosk-title {
  font-size: 1.4rem;
  font-weight: 700;
  display: flex;
  align-items: center;
}

.kiosk-date {
  margin-left: auto;
  font-size: 1.1rem;
  opacity: 0.9;
}

.kiosk-time {
  margin-left: 24px;
  font-size: 1.6rem;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  color: #7c83ff;
}

.kiosk-close {
  margin-left: 16px;
  opacity: 0.5;
}

.kiosk-close:hover {
  opacity: 1;
}

.kiosk-body {
  flex: 1;
  overflow: auto;
  padding: 12px;
}

.kiosk-table {
  width: 100%;
  border-collapse: collapse;
  table-layout: fixed;
}

.kiosk-table th,
.kiosk-table td {
  border: 1px solid #2a2a4a;
  text-align: center;
  vertical-align: middle;
}

.kiosk-time-header {
  width: 80px;
  padding: 10px;
  background: #16213e;
  font-size: 0.85rem;
  font-weight: 600;
  color: #aaa;
}

.kiosk-room-header {
  padding: 10px 6px;
  background: #16213e;
  font-size: 1rem;
  font-weight: 700;
}

.kiosk-building {
  font-size: 0.7rem;
  font-weight: 400;
  opacity: 0.6;
}

.kiosk-time-cell {
  padding: 8px;
  font-weight: 600;
  font-size: 0.9rem;
  color: #8888aa;
  background: #1a1a2e;
  position: relative;
}

.kiosk-now-badge {
  font-size: 0.55rem;
  background: #4caf50;
  color: white;
  padding: 1px 5px;
  border-radius: 3px;
  margin-top: 2px;
  display: inline-block;
}

.kiosk-current-hour {
  background: rgba(63, 81, 181, 0.08);
}

.kiosk-current-hour .kiosk-time-cell {
  color: #7c83ff;
  background: rgba(63, 81, 181, 0.15);
}

.kiosk-slot {
  padding: 3px;
  height: 30px;
  position: relative;
}

.kiosk-time-cell.slot-half {
  color: #666;
  font-size: 0.7rem;
}

.kiosk-slot.kiosk-occupied {
  background: transparent;
}

.kiosk-reservation {
  position: absolute;
  top: 3px;
  left: 3px;
  right: 3px;
  bottom: 3px;
  background: #3f51b5;
  border-radius: 6px;
  padding: 6px 8px;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  text-align: center;
  overflow: hidden;
}

.kiosk-res-time {
  font-weight: 700;
  font-size: 0.85rem;
}

.kiosk-res-purpose {
  font-size: 0.8rem;
  opacity: 0.9;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 100%;
}

.kiosk-classroom {
  margin-left: 24px;
  font-size: 1.2rem;
  font-weight: 600;
  color: #7c83ff;
}

.kiosk-today-header {
  background: #1a237e !important;
  border-bottom: 2px solid #7c83ff;
}

.kiosk-weekend-header {
  background: #2a1a0e !important;
  color: #ffab40;
}

.kiosk-today-cell {
  background: rgba(63, 81, 181, 0.06);
}

.kiosk-weekend-cell {
  background: rgba(255, 171, 64, 0.04);
}

.kiosk-all-day-cell {
  padding: 0 !important;
  vertical-align: top;
}

.kiosk-day-container {
  height: 676px;
}

.kiosk-hour-line {
  border-top-color: #2a2a4a;
}

.kiosk-day-res {
  background: #3f51b5;
}

.kiosk-footer {
  text-align: center;
  padding: 6px;
  font-size: 0.7rem;
  opacity: 0.3;
  flex-shrink: 0;
}
</style>
