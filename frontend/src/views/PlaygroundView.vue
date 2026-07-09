<script setup>
import { computed, onMounted } from 'vue'
import { storeToRefs } from 'pinia'
import DebugPanel from '../components/DebugPanel.vue'
import { useChatStore } from '../stores/chat.store.js'
import { api } from '../services/api.service.js'

const chatStore = useChatStore()
const {
  history,
  logs,
  connectionState,
  isStreaming,
  error,
  userMessage,
  agentId,
  agentOptions,
  activeAgent
} = storeToRefs(chatStore)

const selectedAgentId = computed({
  get: () => agentId.value,
  set: (value) => {
    chatStore.switchAgent(value)
  }
})

const availableAgents = computed(() => agentOptions.value ?? [])
const hasAgents = computed(() => availableAgents.value.length > 0)

const canSend = computed(() => {
  if (!userMessage.value) {
    return false
  }
  const trimmed = userMessage.value.trim()
  return trimmed.length > 0 && connectionState.value !== 'connecting' && !isStreaming.value && hasAgents.value && !!selectedAgentId.value
})

const handleSubmit = async () => {
  if (!canSend.value) {
    return
  }
  await chatStore.send()
}

const handleReset = () => {
  chatStore.resetConversation()
}

const prettyJson = (value) => {
  if (value == null) {
    return '—'
  }
  if (typeof value === 'string') {
    try {
      return JSON.stringify(JSON.parse(value), null, 2)
    } catch {
      return value
    }
  }
  try {
    return JSON.stringify(value, null, 2)
  } catch {
    return String(value)
  }
}

const handleStop = async () => {
  try {
    await api.stopChat(chatStore.conversationId)
    chatStore.addLog('info', 'Stop requested.')
  } catch (err) {
    const message = err instanceof Error ? err.message : String(err)
    chatStore.addLog('error', 'Failed to stop', message)
  }
}

const ensureConnection = async () => {
  try {
    await chatStore.ensureConnected()
  } catch (err) {
    const message = err instanceof Error ? err.message : String(err)
    chatStore.addLog('error', 'Failed to connect', message)
  }
}

onMounted(() => {
  chatStore.loadAgents().finally(() => {
    ensureConnection()
  })
})
</script>

<template>
  <div class="grid gap-6 xl:grid-cols-[minmax(0,2fr)_minmax(320px,1fr)] h-full">
    <section class="rounded-xl border border-slate-800 bg-slate-900/60 flex flex-col">
      <header class="flex items-center justify-between border-b border-slate-800 px-6 py-4">
        <div>
          <h2 class="text-lg font-semibold text-slate-100">Realtime playground</h2>
          <p class="text-sm text-slate-400">Chat with your configured agent and monitor streaming output live.</p>
          <p v-if="activeAgent" class="mt-1 text-xs text-slate-500">{{ activeAgent.description }}</p>
        </div>
        <div class="flex items-center gap-3">
          <label class="text-xs uppercase tracking-wide text-slate-400">Agent</label>
          <select
            v-model="selectedAgentId"
            class="rounded-lg bg-slate-950 border border-slate-700 px-3 py-2 text-sm text-slate-200 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:opacity-60"
            :disabled="!hasAgents"
          >
            <option value="" disabled>Select an agent…</option>
            <option v-for="agent in availableAgents" :key="agent.value" :value="agent.value">
              {{ agent.label }}
            </option>
          </select>
          <button
            type="button"
            class="inline-flex items-center gap-2 rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-sm font-medium text-slate-200 hover:bg-slate-800"
            :disabled="!hasAgents"
            :class="{ 'opacity-60 cursor-not-allowed': !hasAgents }"
            @click="handleReset"
          >
            <span class="flex items-center gap-1">
              <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
                <path stroke-linecap="round" stroke-linejoin="round" d="M12 6v6l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              Reset
            </span>
          </button>
          <button
            type="button"
            class="inline-flex items-center gap-2 rounded-lg border border-amber-600 bg-amber-900/30 px-3 py-2 text-sm font-medium text-amber-200 hover:bg-amber-800/40 disabled:cursor-not-allowed disabled:opacity-60"
            :disabled="!hasAgents || !isStreaming"
            @click="handleStop"
          >
            <span class="flex items-center gap-1">
              <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" viewBox="0 0 24 24" fill="currentColor">
                <rect x="6" y="6" width="12" height="12" rx="2" />
              </svg>
              Stop
            </span>
          </button>
        </div>
      </header>

      <div class="flex-1 overflow-hidden flex flex-col">
        <div class="flex-1 overflow-y-auto px-6 py-4 space-y-4">
          <p v-if="!history.length" class="text-sm text-slate-500">
            Send a prompt to begin a new conversation with the selected agent. You will see streaming tokens appear as soon as the agent responds.
          </p>
          <p v-if="!hasAgents" class="text-sm text-amber-400">
            No agents are configured yet. Register an agent or update configuration to expose at least one agent.
          </p>

          <template v-for="message in history" :key="message.id">
            <div v-if="message.role === 'tool'" class="flex justify-start">
              <div class="max-w-xl min-w-0">
                <button
                  type="button"
                  class="inline-flex items-center gap-2 rounded-full border border-slate-700 bg-slate-800/80 px-3 py-1.5 text-xs text-slate-300 transition-colors hover:border-blue-500 hover:text-slate-100"
                  :aria-expanded="message.expanded"
                  @click="message.expanded = !message.expanded"
                >
                  <svg xmlns="http://www.w3.org/2000/svg" class="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5" aria-hidden="true">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M14.7 6.3a1 1 0 000 1.4l1.6 1.6a1 1 0 001.4 0l3.77-3.77a6 6 0 01-7.94 7.94l-6.91 6.91a2.12 2.12 0 01-3-3l6.91-6.91a6 6 0 017.94-7.94l-3.76 3.76z" />
                  </svg>
                  <span class="font-mono">tool: {{ message.name }}</span>
                  <span v-if="message.status === 'done'" class="text-emerald-400" title="Completed">✓</span>
                  <span v-else class="text-blue-400 animate-pulse" title="Running">…</span>
                  <span class="text-slate-500">{{ message.expanded ? '▾' : '▸' }}</span>
                </button>
                <div v-if="message.expanded" class="mt-2 rounded-lg border border-slate-800 bg-slate-950/70 p-3 space-y-3">
                  <div>
                    <p class="text-[10px] uppercase tracking-wide text-slate-500">Arguments</p>
                    <pre class="mt-1 max-h-48 overflow-auto whitespace-pre-wrap break-all text-xs text-slate-300">{{ prettyJson(message.arguments) }}</pre>
                  </div>
                  <div v-if="message.status === 'done'">
                    <p class="text-[10px] uppercase tracking-wide text-slate-500">Result</p>
                    <pre class="mt-1 max-h-48 overflow-auto whitespace-pre-wrap break-all text-xs text-slate-300">{{ prettyJson(message.result) }}</pre>
                  </div>
                </div>
              </div>
            </div>
            <div
              v-else
              class="flex"
              :class="message.role === 'user' ? 'justify-end' : 'justify-start'"
            >
              <div
                class="max-w-xl rounded-2xl px-4 py-3 shadow-sm"
                :class="message.role === 'user' ? 'bg-blue-600 text-white rounded-br-sm' : 'bg-slate-800 text-slate-100 rounded-bl-sm'"
              >
                <p class="whitespace-pre-wrap text-sm leading-relaxed">{{ message.text }}</p>
                <span v-if="message.streaming" class="text-xs text-blue-200 animate-pulse mt-2 inline-block">streaming…</span>
              </div>
            </div>
          </template>
        </div>

        <footer class="border-t border-slate-800 px-6 py-4 space-y-3">
          <div v-if="error" class="rounded-lg border border-red-500/40 bg-red-950/40 px-4 py-2 text-sm text-red-300">
            {{ error }}
          </div>
          <form class="space-y-3" @submit.prevent="handleSubmit">
            <textarea
              v-model="userMessage"
              rows="4"
              class="w-full rounded-2xl border border-slate-700 bg-slate-950/80 px-4 py-3 text-sm text-slate-200 focus:border-transparent focus:outline-none focus:ring-2 focus:ring-blue-500"
              placeholder="Ask the agent something... (Shift+Enter to send)"
              @keydown.enter.shift.prevent="handleSubmit"
            ></textarea>
            <div class="flex items-center justify-between">
              <span class="text-xs text-slate-500">
                Status: <span class="capitalize">{{ connectionState }}</span>
                <span v-if="isStreaming" class="ml-2 text-blue-400 animate-pulse">generating…</span>
              </span>
              <button
                type="submit"
                class="inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white transition-colors hover:bg-blue-500 disabled:cursor-not-allowed disabled:bg-blue-900"
                :disabled="!canSend"
              >
                <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
                  <path stroke-linecap="round" stroke-linejoin="round" d="M5 12h14m0 0l-4 4m4-4l-4-4" />
                </svg>
                Send
              </button>
            </div>
          </form>
        </footer>
      </div>
    </section>

    <section class="rounded-xl border border-slate-800 bg-slate-900/60 hidden xl:block">
      <DebugPanel
        :logs="logs"
        :connection-state="connectionState"
        @clear="chatStore.clearLogs()"
      />
    </section>
    <section class="rounded-xl border border-slate-800 bg-slate-900/60 xl:hidden">
      <DebugPanel
        :logs="logs"
        :connection-state="connectionState"
        @clear="chatStore.clearLogs()"
      />
    </section>
  </div>
</template>
