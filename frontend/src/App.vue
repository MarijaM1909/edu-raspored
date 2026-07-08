<template>
  <v-app>
    <!-- Bočna navigacija - samo za prijavljene, puna visina (deklarirana prije app-bara) -->
    <v-navigation-drawer
      v-if="auth.isLoggedIn && !isLogin"
      v-model="drawer"
      :permanent="mdAndUp"
      :temporary="!mdAndUp"
      color="surface"
    >
      <!-- Brand na vrhu drawera -->
      <div class="drawer-brand d-flex align-center px-4">
        <v-icon icon="mdi-school" size="28" color="primary" class="mr-2" />
        <span class="text-h6 font-weight-bold">EduRaspored</span>
      </div>
      <v-divider />

      <v-list nav class="py-2">
        <v-list-item
          to="/"
          prepend-icon="mdi-view-dashboard"
          title="Početna"
          @click="closeOnMobile"
        />
        <v-list-item
          to="/schedule"
          prepend-icon="mdi-timetable"
          title="Raspored"
          @click="closeOnMobile"
        />
        <v-list-item
          to="/classrooms"
          prepend-icon="mdi-door"
          title="Učionice"
          @click="closeOnMobile"
        />
        <v-list-item
          to="/reservations"
          prepend-icon="mdi-calendar"
          title="Moje rezervacije"
          @click="closeOnMobile"
        />

        <template v-if="auth.isAdmin">
          <v-list-subheader>Administracija</v-list-subheader>
          <v-list-item
            to="/admin/classrooms"
            prepend-icon="mdi-door"
            title="Učionice"
            @click="closeOnMobile"
          />
          <v-list-item
            to="/admin/subjects"
            prepend-icon="mdi-book-open-variant"
            title="Predmeti"
            @click="closeOnMobile"
          />
          <v-list-item
            to="/admin/users"
            prepend-icon="mdi-account-group"
            title="Korisnici"
            @click="closeOnMobile"
          />
        </template>
      </v-list>

      <!-- Korisnik zakvačen na dno drawera - otvara account popover -->
      <template v-slot:append>
        <v-divider />
        <v-list nav class="py-2">
          <AccountMenu location="end" @logout="handleLogout">
            <template v-slot:activator="{ props }">
              <v-list-item
                v-bind="props"
                class="rounded-lg"
                :title="`${auth.user?.firstName} ${auth.user?.lastName}`"
                :subtitle="auth.roleLabel"
              >
                <template v-slot:prepend>
                  <v-avatar color="secondary" size="40">
                    <span class="text-subtitle-2">{{ initials }}</span>
                  </v-avatar>
                </template>
              </v-list-item>
            </template>
          </AccountMenu>
        </v-list>
      </template>
    </v-navigation-drawer>

    <!-- Gornja traka - samo kad je jedina navigacija (gost na podstranicama, mobitel) -->
    <v-app-bar v-if="showAppBar" color="primary" density="default">
      <!-- Hamburger: samo za prijavljene (otvara privremeni drawer na mobitelu) -->
      <v-app-bar-nav-icon v-if="auth.isLoggedIn" @click="drawer = !drawer" />

      <!-- Brand -->
      <v-app-bar-title style="cursor: pointer" @click="router.push('/')">
        <v-icon icon="mdi-school" class="mr-2" />
        EduRaspored
      </v-app-bar-title>

      <template v-slot:append>
        <!-- Prijavljen korisnik: avatar koji otvara account popover -->
        <AccountMenu v-if="auth.isLoggedIn" location="bottom end" @logout="handleLogout">
          <template v-slot:activator="{ props }">
            <v-avatar
              v-bind="props"
              color="secondary"
              size="40"
              class="mr-2"
              style="cursor: pointer"
            >
              <span class="text-subtitle-1">{{ initials }}</span>
            </v-avatar>
          </template>
        </AccountMenu>

        <!-- Neprijavljen korisnik: samo prijava (raspored se prikazuje na početnoj) -->
        <v-btn
          v-else
          to="/login"
          variant="outlined"
          color="white"
          prepend-icon="mdi-login"
        >
          Prijava
        </v-btn>
      </template>
    </v-app-bar>

    <!-- Glavni sadržaj -->
    <v-main>
      <v-container fluid>
        <router-view />
      </v-container>
    </v-main>

    <!-- Globalni snackbar za notifikacije -->
    <v-snackbar
      v-model="snackbar.show"
      :color="snackbar.color"
      :timeout="3000"
      location="bottom right"
    >
      {{ snackbar.text }}
      <template v-slot:actions>
        <v-btn variant="text" @click="snackbar.show = false">Zatvori</v-btn>
      </template>
    </v-snackbar>
  </v-app>
</template>

<script setup>
import { ref, reactive, computed, provide } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useDisplay } from 'vuetify'
import { useAuthStore } from './stores/auth.js'
import AccountMenu from './components/AccountMenu.vue'

const auth = useAuthStore()
const router = useRouter()
const route = useRoute()
const { mdAndUp } = useDisplay()

const isLogin = computed(() => route.name === 'Login')

// Gornju traku prikazujemo samo kad je ona jedina navigacija:
// - login: bez navigacije
// - gost na početnoj: hero već nosi brand + prijavu
// - prijavljeni na desktopu: stalni bočni izbornik je navigacija
const showAppBar = computed(() => {
  // Gosti dobivaju navigaciju unutar same stranice (hero na početnoj, zaglavlje na rasporedu)
  if (!auth.isLoggedIn) return false
  // Prijavljeni: na desktopu je stalni bočni izbornik dovoljan; traka samo na mobitelu (hamburger)
  if (mdAndUp.value) return false
  return true
})

// Drawer je otvoren po defaultu na desktopu
const drawer = ref(mdAndUp.value)

// Inicijali korisnika za avatar (npr. "AK")
const initials = computed(() => {
  const f = auth.user?.firstName?.[0] || ''
  const l = auth.user?.lastName?.[0] || ''
  return (f + l).toUpperCase()
})

// Zatvori drawer nakon klika samo na mobilnim uređajima
function closeOnMobile() {
  if (!mdAndUp.value) {
    drawer.value = false
  }
}

// Globalni snackbar - providamo ga svim komponentama
const snackbar = reactive({
  show: false,
  text: '',
  color: 'success'
})

function showSnackbar(text, color = 'success') {
  snackbar.text = text
  snackbar.color = color
  snackbar.show = true
}

provide('showSnackbar', showSnackbar)

// Odjava korisnika
function handleLogout() {
  auth.logout()
  router.push('/')
  showSnackbar('Uspješno ste se odjavili', 'info')
}
</script>

<style scoped>
.drawer-brand {
  height: 64px;
}
</style>
