<script setup>
import { computed, ref, toRefs } from 'vue'

const props = defineProps({
  logs: {
    type: Array,
    default: () => []
  },
  connectionState: {
    type: String,
    default: 'disconnected'
  }
})

const emit = defineEmits(['clear'])

const isOpen = ref(true)

const { connectionState, logs } = toRefs(props)

const connectionBadgeClass = computed(() => {
  switch (connectionState.value) {
    case 'connected':
      return 'text-green-400 bg-green-500/10'
    case 'reconnecting':
      return 'text-yellow-400 bg-yellow-500/10'
    case 'error':
      return 'text-red-400 bg-red-500/10'
    default:
      return 'text-slate-400 bg-slate-500/10'
  }
})

const levelClass = (level) => {
  const map = {
    info: 'text-green-400',
    debug: 'text-blue-400',
    warn: 'text-yellow-400',
    error: 'text-red-400'
  }
  return map[level] ?? 'text-slate-400'
}

const levelLabel = (level) => level?.toUpperCase?.() ?? 'LOG'

const formatTime = (value) => {
  if (!value) {
    return ''
  }
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) {
    return ''
  }
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}
</script>

<template>
  <div class="rounded-xl border border-slate-800 bg-slate-900/60 flex flex-col h-full">
    <header class="flex items-center justify-between border-b border-slate-800 px-4 py-3">
      <div class="flex items-center gap-2">
        <h3 class="font-semibold text-slate-200">Logs &amp; Telemetry</h3>
        <span :class="['text-xs font-medium px-2 py-1 rounded-full', connectionBadgeClass]">{{ connectionState }}</span>
      </div>
      <div class="flex items-center gap-2">
        <button
          type="button"
          class="inline-flex items-center rounded-md border border-slate-700 bg-slate-900 px-2 py-1 text-xs font-medium text-slate-200 hover:bg-slate-800"
          @click="emit('clear')"
        >
          Clear
        </button>
        <button
          type="button"
          class="inline-flex items-center rounded-md border border-slate-700 bg-slate-900 p-1 text-slate-200 hover:bg-slate-800"
          @click="isOpen = !isOpen"
          :aria-expanded="isOpen"
        >
          <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
            <path stroke-linecap="round" stroke-linejoin="round" d="M6 9l6 6 6-6" />
          </svg>
        </button>
      </div>
    </header>
    <div v-if="isOpen" class="flex-1 overflow-y-auto px-4 py-3 text-xs font-mono text-slate-300 space-y-2">
      <p v-if="logs.length === 0" class="text-slate-500 text-sm">Logs will appear here when you interact with the playground.</p>
      <div
        v-for="log in logs"
        :key="log.id"
        class="flex items-start gap-3"
      >
        <span :class="['font-semibold', levelClass(log.level)]">[{{ levelLabel(log.level) }}]</span>
        <div class="flex-1">
          <div class="flex items-center gap-2">
            <span>{{ log.message }}</span>
            <span class="text-slate-500">{{ formatTime(log.timestamp) }}</span>
          </div>
          <div v-if="log.detail" class="text-slate-500 break-words">{{ log.detail }}</div>
          <pre v-if="log.parsed" class="mt-1 rounded bg-slate-950/60 p-2 text-[11px] text-slate-300 overflow-auto">{{ JSON.stringify(log.parsed, null, 2) }}</pre>
        </div>
      </div>
    </div>
  </div>
</template>
