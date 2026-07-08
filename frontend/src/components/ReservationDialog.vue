<template>
  <v-dialog
    :model-value="modelValue"
    @update:model-value="$emit('update:modelValue', $event)"
    max-width="500"
    persistent
  >
    <v-card>
      <v-card-title>
        <v-icon :icon="isEdit ? 'mdi-calendar-edit' : 'mdi-calendar-plus'" class="mr-2" />
        {{ isEdit ? 'Uredi rezervaciju' : 'Nova rezervacija' }}
      </v-card-title>

      <v-card-text>
        <!-- Greska -->
        <v-alert
          v-if="error"
          type="error"
          variant="tonal"
          closable
          class="mb-4"
          @click:close="error = ''"
        >
          {{ error }}
        </v-alert>

        <v-form ref="formRef">
          <!-- Odabir učionice (ako nije unaprijed zadana) -->
          <v-select
            v-if="isEdit || !classroomId"
            v-model="form.classroomId"
            :items="classrooms"
            item-title="name"
            item-value="id"
            label="Učionica"
            prepend-inner-icon="mdi-door"
            :rules="[rules.required]"
            class="mb-2"
          />

          <!-- Datum -->
          <v-text-field
            v-model="form.date"
            label="Datum"
            type="date"
            :min="todayStr"
            prepend-inner-icon="mdi-calendar"
            :rules="[rules.required]"
            class="mb-2"
          />

          <!-- Vrijeme početka -->
          <v-select
            v-model="form.startTime"
            :items="timeOptions"
            label="Početak"
            prepend-inner-icon="mdi-clock-start"
            :rules="[rules.required]"
            class="mb-2"
          />

          <!-- Vrijeme završetka -->
          <v-select
            v-model="form.endTime"
            :items="endTimeOptions"
            label="Završetak"
            prepend-inner-icon="mdi-clock-end"
            :rules="[rules.required]"
            class="mb-2"
          />

          <!-- Predmet -->
          <v-autocomplete
            v-model="form.subjectId"
            :items="subjects"
            item-title="displayName"
            item-value="id"
            label="Predmet"
            prepend-inner-icon="mdi-book-open-variant"
            :rules="[rules.required]"
            class="mb-2"
          />

          <!-- Svrha -->
          <v-text-field
            v-model="form.purpose"
            label="Napomena"
            prepend-inner-icon="mdi-text"
            placeholder="npr. Predavanje iz OOP-a"
            :rules="[rules.maxPurpose]"
            counter="300"
            class="mb-2"
          />
        </v-form>
      </v-card-text>

      <v-card-actions>
        <v-spacer />
        <v-btn variant="text" @click="close">Odustani</v-btn>
        <v-btn
          color="primary"
          variant="tonal"
          :loading="saving"
          @click="submitReservation"
        >
          {{ isEdit ? 'Spremi' : 'Rezerviraj' }}
        </v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<script setup>
import { ref, reactive, computed, watch, onMounted, inject } from 'vue'
import api from '../services/api.js'

const props = defineProps({
  modelValue: Boolean,
  classroomId: {
    type: Number,
    default: null
  },
  initialDate: {
    type: String,
    default: null
  },
  initialStartTime: {
    type: String,
    default: null
  },
  // Ako je zadano, dialog radi u načinu uređivanja
  reservation: {
    type: Object,
    default: null
  }
})

const emit = defineEmits(['update:modelValue', 'saved'])

const showSnackbar = inject('showSnackbar')

// Način uređivanja postojeće rezervacije
const isEdit = computed(() => !!props.reservation)

const classrooms = ref([])
const subjects = ref([])
const saving = ref(false)
const error = ref('')
const formRef = ref(null)

const form = reactive({
  classroomId: null,
  date: new Date().toISOString().split('T')[0],
  startTime: null,
  endTime: null,
  purpose: '',
  subjectId: null
})

const rules = {
  required: v => !!v || 'Ovo polje je obavezno',
  maxPurpose: v => !v || v.length <= 300 || 'Napomena može imati najviše 300 znakova'
}

// Današnji datum (ISO, lokalno) - minimalni datum za rezervaciju
const todayStr = computed(() => {
  const d = new Date()
  const y = d.getFullYear()
  const m = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${y}-${m}-${day}`
})

// Generiraj opcije za vrijeme (8:00 do 20:00, svakih 15 min)
const timeOptions = computed(() => {
  const options = []
  for (let h = 8; h < 20; h++) {
    for (const m of ['00', '15', '30', '45']) {
      options.push(`${h.toString().padStart(2, '0')}:${m}`)
    }
  }
  options.push('20:00')
  return options
})

// Opcije za završetak - samo vremena nakon početka
const endTimeOptions = computed(() => {
  if (!form.startTime) return timeOptions.value
  return timeOptions.value.filter(t => t > form.startTime)
})

// Kad se otvori dialog, resetiraj formu
watch(() => props.modelValue, (newVal) => {
  if (!newVal) return
  error.value = ''
  if (isEdit.value) {
    // Pred-popuni iz postojeće rezervacije
    const r = props.reservation
    form.classroomId = r.classroomId
    form.date = (r.date || '').substring(0, 10)
    form.startTime = (r.startTime || '').substring(0, 5)
    form.endTime = (r.endTime || '').substring(0, 5)
    form.purpose = r.purpose || ''
    form.subjectId = r.subjectId ?? null
  } else {
    form.classroomId = props.classroomId
    form.date = props.initialDate || todayStr.value
    form.startTime = props.initialStartTime || null
    form.endTime = null
    form.purpose = ''
    form.subjectId = null
  }
  fetchClassrooms()
  fetchSubjects()
})

// Ako promjena početka učini kraj nevažećim, resetiraj kraj
watch(() => form.startTime, () => {
  if (form.endTime && form.endTime <= form.startTime) {
    form.endTime = null
  }
})

async function fetchClassrooms() {
  // U načinu uređivanja uvijek dohvati (odabir učionice je vidljiv)
  if (props.classroomId && !isEdit.value) return
  try {
    const response = await api.get('/classrooms')
    classrooms.value = response.data
  } catch (err) {
    console.error('Greška pri dohvaćanju učionica:', err)
  }
}

async function fetchSubjects() {
  try {
    const response = await api.get('/subjects')
    subjects.value = response.data.map(s => ({
      ...s,
      displayName: s.code ? `${s.code} - ${s.name}` : s.name
    }))
  } catch (err) {
    console.error('Greška pri dohvaćanju predmeta:', err)
  }
}

// Pošalji rezervaciju
// Dodatne poslovne provjere na klijentu prije slanja
function validateBusinessRules() {
  error.value = ''
  if (form.endTime <= form.startTime) {
    error.value = 'Vrijeme završetka mora biti nakon vremena početka.'
    return false
  }
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  const selected = new Date(form.date + 'T00:00:00')
  if (selected < today) {
    error.value = 'Ne možete rezervirati termin u prošlosti.'
    return false
  }
  // Ako je datum danas, početak ne smije biti u prošlosti
  if (selected.getTime() === today.getTime()) {
    const now = new Date()
    const nowMin = now.getHours() * 60 + now.getMinutes()
    const [sh, sm] = form.startTime.split(':').map(Number)
    if (sh * 60 + sm < nowMin) {
      error.value = 'Početak termina je već prošao. Odaberite kasnije vrijeme.'
      return false
    }
  }
  return true
}

async function submitReservation() {
  const { valid } = await formRef.value.validate()
  if (!valid) return
  if (!validateBusinessRules()) return

  saving.value = true
  error.value = ''

  const payload = {
    classroomId: form.classroomId || props.classroomId,
    date: form.date,
    startTime: form.startTime,
    endTime: form.endTime,
    purpose: form.purpose,
    subjectId: form.subjectId || null
  }

  try {
    if (isEdit.value) {
      await api.put(`/reservations/${props.reservation.id}`, payload)
      showSnackbar('Rezervacija je uspješno ažurirana.')
    } else {
      await api.post('/reservations', payload)
      showSnackbar('Rezervacija je uspješno kreirana!')
    }
    emit('saved')
    close()
  } catch (err) {
    if (err.response?.status === 409) {
      error.value = 'Učionica je već rezervirana u tom terminu. Odaberite drugi termin.'
    } else {
      const data = err.response?.data
      error.value = (typeof data === 'string' ? data : data?.message) || 'Greška pri spremanju rezervacije.'
    }
  } finally {
    saving.value = false
  }
}

function close() {
  emit('update:modelValue', false)
}

onMounted(() => {
  fetchClassrooms()
  fetchSubjects()
})
</script>
