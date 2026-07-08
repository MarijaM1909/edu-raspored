<template>
  <v-card class="status-board">
    <v-card-text>
      <!-- Zaglavlje: sat + sažetak -->
      <div class="d-flex align-center flex-wrap ga-3 mb-4">
        <div>
          <div class="text-overline text-medium-emphasis">Trenutno stanje</div>
          <div class="text-h6 font-weight-bold d-flex align-center">
            <v-icon icon="mdi-clock-outline" size="20" color="primary" class="mr-1" />
            {{ clock }}
          </div>
        </div>
        <v-spacer />
        <div class="d-flex ga-2">
          <v-chip color="success" variant="flat" size="large">
            <v-icon start icon="mdi-lock-open-variant" /> {{ freeCount }} slobodno
          </v-chip>
          <v-chip color="error" variant="tonal" size="large">
            <v-icon start icon="mdi-lock" /> {{ occupiedCount }} zauzeto
          </v-chip>
        </div>
      </div>

      <div v-if="loading" class="text-center py-8">
        <v-progress-circular indeterminate color="primary" />
      </div>

      <v-alert v-else-if="roomStatuses.length === 0" type="info" variant="tonal">
        Nema dostupnih učionica.
      </v-alert>

      <!-- Mreža učionica -->
      <div v-else class="room-grid">
        <div
          v-for="room in roomStatuses"
          :key="room.id"
          class="room-tile"
          :class="room.occupied ? 'is-occupied' : 'is-free'"
        >
          <div class="d-flex align-center justify-space-between mb-1">
            <span class="text-subtitle-1 font-weight-bold">{{ room.name }}</span>
            <v-icon
              :icon="room.occupied ? 'mdi-lock' : 'mdi-lock-open-variant'"
              :color="room.occupied ? 'error' : 'success'"
              size="18"
            />
          </div>
          <div
            class="text-body-2 font-weight-bold"
            :class="room.occupied ? 'text-error' : 'text-success'"
          >
            {{ room.occupied ? 'Zauzeto' : 'Slobodno' }}
          </div>
          <div class="text-caption text-medium-emphasis">{{ room.detail }}</div>
        </div>
      </div>
    </v-card-text>
  </v-card>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'
import api from '../services/api.js'

const loading = ref(true)
const classrooms = ref([])
const reservations = ref([])
const clock = ref('')
const nowMin = ref(0)

let clockTimer = null
let dataTimer = null

function timeToMin(t) {
  const p = t.split(':')
  return parseInt(p[0]) * 60 + parseInt(p[1])
}

function fmt(t) {
  return t ? t.substring(0, 5) : ''
}

function todayISO() {
  const d = new Date()
  const y = d.getFullYear()
  const m = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${y}-${m}-${day}`
}

// Osvježi sat i "sada" u minutama
function tick() {
  const d = new Date()
  clock.value = d.toLocaleTimeString('hr-HR', { hour: '2-digit', minute: '2-digit' })
  nowMin.value = d.getHours() * 60 + d.getMinutes()
}

// Status svake učionice u ovom trenutku
const roomStatuses = computed(() => {
  const now = nowMin.value
  return classrooms.value.map(c => {
    const res = reservations.value
      .filter(r => r.classroomId === c.id && r.status !== 'cancelled')
      .sort((a, b) => timeToMin(a.startTime) - timeToMin(b.startTime))

    const current = res.find(r => timeToMin(r.startTime) <= now && now < timeToMin(r.endTime))
    if (current) {
      return { id: c.id, name: c.name, occupied: true, detail: `do ${fmt(current.endTime)}` }
    }

    const next = res.find(r => timeToMin(r.startTime) > now)
    return {
      id: c.id,
      name: c.name,
      occupied: false,
      detail: next ? `sljedeće u ${fmt(next.startTime)}` : 'slobodno do kraja dana'
    }
  })
})

const freeCount = computed(() => roomStatuses.value.filter(r => !r.occupied).length)
const occupiedCount = computed(() => roomStatuses.value.filter(r => r.occupied).length)

async function fetchData() {
  try {
    const [c, r] = await Promise.all([
      api.get('/classrooms'),
      api.get('/reservations', { params: { date: todayISO() } })
    ])
    classrooms.value = c.data
    reservations.value = r.data
  } catch (err) {
    console.error('Greška pri dohvaćanju stanja učionica:', err)
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  tick()
  fetchData()
  clockTimer = setInterval(tick, 30000)        // osvježi "sada" svakih 30s
  dataTimer = setInterval(fetchData, 300000)   // ponovno dohvati rezervacije svakih 5 min
})

onUnmounted(() => {
  clearInterval(clockTimer)
  clearInterval(dataTimer)
})
</script>

<style scoped>
.room-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(160px, 1fr));
  gap: 12px;
}

.room-tile {
  border: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
  border-left-width: 4px;
  border-radius: 12px;
  padding: 12px 14px;
  transition: box-shadow 0.2s, transform 0.2s;
}

.room-tile:hover {
  box-shadow: 0 2px 12px rgba(0, 0, 0, 0.08);
  transform: translateY(-1px);
}

.room-tile.is-free {
  border-left-color: rgb(var(--v-theme-success));
}

.room-tile.is-occupied {
  border-left-color: rgb(var(--v-theme-error));
  background: rgba(var(--v-theme-error), 0.03);
}
</style>
