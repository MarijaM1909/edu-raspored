<template>
  <div>
    <!-- ================= NEPRIJAVLJENI: POČETNA / LANDING ================= -->
    <template v-if="!auth.isLoggedIn">
      <!-- Hero -->
      <v-sheet class="hero rounded-xl mb-6 pa-8 pa-md-12">
        <div class="hero-inner">
          <v-icon icon="mdi-school" size="56" class="mb-3" />
          <h1 class="text-h3 text-md-h2 font-weight-bold mb-2">EduRaspored</h1>
          <p class="text-h6 font-weight-regular hero-sub mb-6">
            Pregled zauzeća i rezervacija učionica — sve na jednom mjestu.
          </p>
          <div class="d-flex flex-wrap ga-3">
            <v-btn size="large" color="white" class="text-primary" prepend-icon="mdi-timetable" to="/schedule">
              Pogledaj raspored
            </v-btn>
            <v-btn size="large" variant="outlined" color="white" prepend-icon="mdi-login" to="/login">
              Prijava
            </v-btn>
          </div>
        </div>
      </v-sheet>

      <!-- Uživo status učionica -->
      <RoomStatusBoard class="mb-6" />

      <!-- Značajke -->
      <v-row>
        <v-col v-for="f in features" :key="f.title" cols="12" md="4">
          <v-card class="h-100" variant="tonal" :color="f.color">
            <v-card-text class="text-center py-6">
              <v-icon :icon="f.icon" size="44" class="mb-3" />
              <div class="text-h6 font-weight-bold mb-1">{{ f.title }}</div>
              <div class="text-body-2 text-medium-emphasis">{{ f.text }}</div>
            </v-card-text>
          </v-card>
        </v-col>
      </v-row>
    </template>

    <!-- ================= PRIJAVLJENI: DASHBOARD ================= -->
    <template v-else>
      <!-- Pozdravna poruka -->
      <div class="d-flex align-center flex-wrap ga-3 mb-6">
        <div>
          <h1 class="text-h4 font-weight-bold">
            Dobrodošli, {{ auth.user?.firstName }}!
          </h1>
          <div class="text-body-2 text-medium-emphasis">{{ todayLabel }}</div>
        </div>
        <v-spacer />
        <v-btn color="primary" prepend-icon="mdi-plus" @click="showReservationDialog = true">
          Nova rezervacija
        </v-btn>
      </div>

      <!-- Uživo status učionica -->
      <RoomStatusBoard class="mb-6" />

      <!-- Brze akcije -->
      <v-row class="mb-6">
        <v-col cols="12" sm="4">
          <v-btn color="primary" size="large" block prepend-icon="mdi-timetable" to="/schedule">
            Raspored
          </v-btn>
        </v-col>
        <v-col cols="12" sm="4">
          <v-btn color="secondary" size="large" block prepend-icon="mdi-door" to="/classrooms">
            Učionice
          </v-btn>
        </v-col>
        <v-col cols="12" sm="4">
          <v-btn color="accent" size="large" block prepend-icon="mdi-calendar" to="/reservations">
            Moje rezervacije
          </v-btn>
        </v-col>
      </v-row>

      <!-- Današnje rezervacije -->
      <v-card>
        <v-card-title class="d-flex align-center">
          <v-icon icon="mdi-calendar-today" class="mr-2" />
          Današnje rezervacije
        </v-card-title>

        <v-card-text>
          <div v-if="loading" class="text-center py-4">
            <v-progress-circular indeterminate color="primary" />
          </div>

          <v-alert
            v-else-if="todayReservations.length === 0"
            type="info"
            variant="tonal"
          >
            Nema rezervacija za danas.
          </v-alert>

          <v-list v-else>
            <v-list-item
              v-for="res in todayReservations"
              :key="res.id"
              :subtitle="`${fmtTime(res.startTime)} - ${fmtTime(res.endTime)} | ${res.purpose || 'Bez opisa'}`"
            >
              <template v-slot:prepend>
                <v-icon icon="mdi-clock" color="primary" />
              </template>
              <v-list-item-title>
                {{ res.classroom?.name || 'Učionica' }}
              </v-list-item-title>
              <template v-slot:append>
                <v-chip size="small" color="success" variant="tonal">
                  {{ fmtTime(res.startTime) }} - {{ fmtTime(res.endTime) }}
                </v-chip>
              </template>
            </v-list-item>
          </v-list>
        </v-card-text>
      </v-card>

      <!-- Dialog za novu rezervaciju -->
      <ReservationDialog
        v-model="showReservationDialog"
        @saved="onReservationSaved"
      />
    </template>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, inject } from 'vue'
import api from '../services/api.js'
import { useAuthStore } from '../stores/auth.js'
import ReservationDialog from '../components/ReservationDialog.vue'
import RoomStatusBoard from '../components/RoomStatusBoard.vue'

const auth = useAuthStore()
const showSnackbar = inject('showSnackbar')

const loading = ref(true)
const showReservationDialog = ref(false)
const todayReservations = ref([])

// Značajke na landing stranici
const features = [
  {
    icon: 'mdi-calendar-month',
    color: 'primary',
    title: 'Dnevni i tjedni prikaz',
    text: 'Pregledajte zauzeća po danu ili kroz cijeli tjedan.'
  },
  {
    icon: 'mdi-monitor',
    color: 'secondary',
    title: 'Kiosk način',
    text: 'Prikaz preko cijelog ekrana za hodnike i ulaze (F11).'
  },
  {
    icon: 'mdi-calendar-check',
    color: 'success',
    title: 'Rezervacije',
    text: 'Prijavljeni korisnici rezerviraju slobodne termine u par klikova.'
  }
]

const todayLabel = computed(() =>
  new Date().toLocaleDateString('hr-HR', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  })
)

function fmtTime(t) {
  return t ? t.substring(0, 5) : ''
}

// Današnje rezervacije za prijavljene korisnike
async function fetchDashboardData() {
  if (!auth.isLoggedIn) return

  loading.value = true
  try {
    const today = new Date().toISOString().split('T')[0]
    const res = await api.get('/reservations', { params: { date: today } })
    todayReservations.value = res.data
  } catch (err) {
    console.error('Greška pri dohvaćanju podataka:', err)
  } finally {
    loading.value = false
  }
}

function onReservationSaved() {
  fetchDashboardData()
}

onMounted(() => {
  fetchDashboardData()
})
</script>

<style scoped>
.hero {
  background: linear-gradient(135deg, rgb(var(--v-theme-primary)) 0%, rgb(var(--v-theme-secondary)) 100%);
  color: #fff;
  position: relative;
  overflow: hidden;
}

.hero-inner {
  position: relative;
  z-index: 1;
}

.hero-sub {
  opacity: 0.9;
  max-width: 520px;
}

/* Dekorativni krugovi u pozadini heroja */
.hero::after {
  content: '';
  position: absolute;
  right: -70px;
  top: -70px;
  width: 280px;
  height: 280px;
  border-radius: 50%;
  background: rgba(255, 255, 255, 0.08);
}

.hero::before {
  content: '';
  position: absolute;
  right: 80px;
  bottom: -110px;
  width: 200px;
  height: 200px;
  border-radius: 50%;
  background: rgba(255, 255, 255, 0.06);
}
</style>
