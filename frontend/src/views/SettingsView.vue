<template>
  <div class="space-y-6">
    <!-- Tool Executors (now first) -->
    <section class="rounded-xl border border-slate-800 bg-slate-900/60">
      <details open class="p-5 space-y-4">
        <summary class="flex items-center justify-between cursor-pointer">
          <h3 class="text-lg font-semibold text-slate-200">Tool Executors</h3>
          <button type="button" class="text-sm text-slate-400 hover:text-slate-200" :disabled="loading" @click.stop="loadSummary">Refresh</button>
        </summary>
        <p class="text-sm text-slate-400">Choose the underlying providers for each tool. Use Single mode to pick one provider or Parallel to query multiple and merge results.</p>
        <div v-if="executors.length === 0" class="text-sm text-slate-500">No executor configurations available.</div>
        <div v-else class="space-y-4">
          <div v-for="cfg in executors" :key="cfg.tool" class="rounded-lg border border-slate-800 bg-slate-900/70 p-4">
            <div class="flex items-center justify-between">
              <div>
                <p class="text-xs uppercase tracking-wide text-slate-500">Tool</p>
                <h4 class="text-base font-semibold text-slate-100">{{ cfg.tool }}</h4>
              </div>
              <div class="flex items-center gap-3">
                <label class="text-sm text-slate-300">Mode</label>
                <select v-model="cfg.mode" class="rounded-md bg-slate-900 border border-slate-700 px-3 py-1 text-slate-100">
                  <option value="single">Single</option>
                  <option value="parallel">Parallel</option>
                </select>
              </div>
            </div>
            <div class="mt-3 grid gap-3 md:grid-cols-2">
              <div class="space-y-2">
                <p class="text-xs text-slate-400">Providers</p>
                <div class="flex flex-wrap items-center gap-3 text-sm text-slate-200">
                  <template v-for="p in (providerMap[cfg.tool] || [])" :key="`${cfg.tool}:${p}`">
                    <label class="inline-flex items-center gap-2">
                      <input type="checkbox" :checked="cfg.selectedProviders?.includes(p)" @change="(e)=>toggleProvider(cfg,p,e.target.checked)" />
                      {{ p }}
                    </label>
                  </template>
                </div>
              </div>
              <div class="text-right">
                <button type="button" class="px-4 py-2 rounded-lg bg-sky-600 text-white hover:bg-sky-500" @click="saveExecutor(cfg)">Save</button>
              </div>
            </div>
          </div>
        </div>
      </details>
    </section>

    <!-- Environment Variables (now second) -->
    <section v-if="summary" class="rounded-xl border border-slate-800 bg-slate-900/60">
      <details open class="p-5 space-y-4">
        <summary class="flex items-center justify-between cursor-pointer">
          <h3 class="text-lg font-semibold text-slate-200">Environment Variables</h3>
          <span class="text-xs text-slate-400">Values are masked where sensitive.</span>
        </summary>
        <div class="grid gap-4 md:grid-cols-2">
          <div v-for="env in (summary.envVars || [])" :key="env.name" class="rounded-lg border border-slate-800 bg-slate-900/70 p-4">
            <dt class="text-slate-400">{{ env.name }}<span v-if="env.source" class="ml-2 text-xs text-slate-500">({{ env.source }})</span></dt>
            <dd class="mt-1 text-slate-200 break-all">{{ env.value ?? '—' }}</dd>
          </div>
        </div>
        <p class="text-xs text-slate-500">Set these via dotnet user-secrets, environment variables, or appsettings files.</p>
      </details>
    </section>

    <!-- Environment summary (now last) -->
    <section class="rounded-xl border border-slate-800 bg-slate-900/60">
      <details open class="p-5 space-y-4">
        <summary class="flex items-center justify-between cursor-pointer">
          <h2 class="text-2xl font-semibold text-slate-200">Environment</h2>
          <button type="button" class="text-sm text-slate-400 hover:text-slate-200" :disabled="loading" @click.stop="loadSummary">
            Refresh
          </button>
        </summary>
        <p v-if="loading" class="text-sm text-slate-400">Fetching environment summary…</p>
        <p v-else-if="error" class="text-sm text-red-400">{{ error }}</p>
        <dl v-else class="grid gap-4 sm:grid-cols-2 text-sm">
          <div class="rounded-lg border border-slate-800 bg-slate-900/70 p-4">
            <dt class="text-slate-400">Backend base URL</dt>
            <dd class="mt-1 font-mono text-slate-200 break-all">{{ endpoint }}</dd>
          </div>
          <div class="rounded-lg border border-slate-800 bg-slate-900/70 p-4">
            <dt class="text-slate-400">Frontend build</dt>
            <dd class="mt-1 text-slate-200">Vite + Vue 3</dd>
          </div>
          <div v-if="summary && (typeof summary.azureEnabled === 'boolean' || summary.azureEndpoint || summary.azureModel)" class="rounded-lg border border-slate-800 bg-slate-900/70 p-4">
            <dt class="text-slate-400">Model endpoint</dt>
            <dd class="mt-1 text-slate-200">{{ summary.azureEnabled ? 'Configured' : 'Not configured' }}</dd>
            <p v-if="summary.azureEnabled && (summary.azureEndpoint || summary.azureModel)" class="mt-2 text-xs text-slate-500 break-all">{{ summary.azureEndpoint }} · {{ summary.azureModel }}</p>
          </div>
          <div v-if="summary && summary.generatedAt" class="rounded-lg border border-slate-800 bg-slate-900/70 p-4">
            <dt class="text-slate-400">Snapshot Generated</dt>
            <dd class="mt-1 text-slate-200">{{ new Date(summary.generatedAt).toLocaleString() }}</dd>
          </div>
        </dl>
        <div v-if="summary" class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 text-center">
          <button type="button" @click="openDetails('agents')" class="rounded-xl border border-slate-800 bg-slate-950/60 p-4 hover:border-blue-500 text-left">
            <p class="text-xs uppercase tracking-wide text-slate-500">Agents</p>
            <p class="mt-1 text-3xl font-semibold text-slate-100">{{ summary.agentCount }}</p>
          </button>
          <button type="button" @click="openDetails('workflows')" class="rounded-xl border border-slate-800 bg-slate-950/60 p-4 hover:border-blue-500 text-left">
            <p class="text-xs uppercase tracking-wide text-slate-500">Workflows</p>
            <p class="mt-1 text-3xl font-semibold text-slate-100">{{ summary.workflowCount }}</p>
          </button>
          <button type="button" @click="openDetails('tools')" class="rounded-xl border border-slate-800 bg-slate-950/60 p-4 hover:border-blue-500 text-left">
            <p class="text-xs uppercase tracking-wide text-slate-500">Tools</p>
            <p class="mt-1 text-3xl font-semibold text-slate-100">{{ summary.toolCount }}</p>
          </button>
        </div>
      </details>
    </section>

    <!-- Detail drawer -->
    <section v-if="activeDetail" class="rounded-xl border border-slate-800 bg-slate-900/40 p-5">
      <div class="flex items-center justify-between">
        <h3 class="font-semibold text-lg text-slate-200">{{ detailTitle }}</h3>
        <button type="button" class="text-slate-400 hover:text-slate-200" @click="() => { activeDetail = null; detailContent = '' }" aria-label="Close details">
          <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
            <path stroke-linecap="round" stroke-linejoin="round" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </button>
      </div>
      <div v-if="activeDetail==='agents'" class="mt-3 grid gap-2 md:grid-cols-2">
        <div v-for="a in (summary?.agents||[])" :key="a.id" class="rounded-lg border border-slate-800 bg-slate-900/70 p-3">
          <div class="flex items-center justify-between">
            <div>
              <p class="text-xs text-slate-500">{{ a.id }}</p>
              <h4 class="text-slate-100 font-semibold">{{ a.name }}</h4>
            </div>
            <span class="text-[11px] uppercase tracking-wide text-slate-400">{{ a.runtimeKind }}</span>
          </div>
          <p v-if="a.description" class="text-xs text-slate-400 mt-1">{{ a.description }}</p>
          <p class="text-xs text-slate-500 mt-1">Tools: {{ a.toolCount }} · Workflows: {{ a.workflowCount }}</p>
        </div>
      </div>
      <div v-else-if="activeDetail==='tools'" class="mt-3 grid gap-2 md:grid-cols-2">
        <div v-for="t in (summary?.tools||[])" :key="t.id" class="rounded-lg border border-slate-800 bg-slate-900/70 p-3">
          <p class="text-xs text-slate-500">{{ t.category }}</p>
          <h4 class="text-slate-100 font-semibold">{{ t.name }}</h4>
          <p class="text-xs text-slate-400 mt-1">{{ t.description || '—' }}</p>
          <code class="text-[11px] text-slate-500">{{ t.id }}</code>
        </div>
      </div>
      <div v-else-if="activeDetail==='workflows'" class="mt-3 grid gap-2 md:grid-cols-2">
        <div v-for="w in (summary?.workflows||[])" :key="w.id" class="rounded-lg border border-slate-800 bg-slate-900/70 p-3">
          <p class="text-xs text-slate-500">{{ w.category }}</p>
          <h4 class="text-slate-100 font-semibold">{{ w.id }}</h4>
        </div>
      </div>
      <pre v-else class="mt-3 rounded-lg border border-slate-800 bg-slate-950/70 p-4 text-xs text-slate-200 overflow-auto whitespace-pre-wrap">{{ detailContent }}</pre>
    </section>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { api } from '../services/api.service.js'
import { apiUrl } from '../services/runtime-config.js'

// Endpoint to show in UI. When embedded (no VITE_API_BASE), API calls are
// same-origin relative, so display the resolved origin + base path.
const endpoint = import.meta.env.VITE_API_BASE || `${window.location.origin}${apiUrl('')}`

// Reactive state
const loading = ref(false)
const error = ref('')
const summary = ref(null)
const executors = ref([])
const providerMap = ref({})

// Detail drawer state
const activeDetail = ref(null)
const detailTitle = ref('')
const detailContent = ref('')

function toggleProvider(cfg, provider, checked) {
  const current = Array.isArray(cfg.selectedProviders) ? [...cfg.selectedProviders] : []
  if (cfg.mode === 'single') {
    // In single mode, selecting a provider replaces previous selection
    if (checked) {
      cfg.selectedProviders = [provider]
    } else if (current.includes(provider)) {
      cfg.selectedProviders = []
    }
  } else {
    // Parallel mode allows multiple selections
    if (checked && !current.includes(provider)) {
      current.push(provider)
    } else if (!checked) {
      const idx = current.indexOf(provider)
      if (idx >= 0) current.splice(idx, 1)
    }
    cfg.selectedProviders = current
  }
}

async function saveExecutor(cfg) {
  try {
    await api.updateExecutor({
      tool: cfg.tool,
      mode: cfg.mode || 'single',
      selectedProviders: Array.isArray(cfg.selectedProviders) ? cfg.selectedProviders : []
    })
  } catch (e) {
    console.error('Failed to save executor', e)
    alert(e?.message || 'Failed to save executor')
  }
}

function openDetails(kind) {
  activeDetail.value = kind
  switch (kind) {
    case 'agents':
      detailTitle.value = 'Agents'
      detailContent.value = JSON.stringify({ count: summary.value?.agentCount ?? 0 }, null, 2)
      break
    case 'workflows':
      detailTitle.value = 'Workflows'
      detailContent.value = JSON.stringify({ count: summary.value?.workflowCount ?? 0 }, null, 2)
      break
    case 'tools':
      detailTitle.value = 'Tools'
      detailContent.value = JSON.stringify({ count: summary.value?.toolCount ?? 0 }, null, 2)
      break
    default:
      detailTitle.value = 'Details'
      detailContent.value = ''
  }
}

async function loadSummary() {
  loading.value = true
  error.value = ''
  try {
    const s = await api.getEnvironmentSummary()
    summary.value = s

    const ex = await api.getExecutors()
    if (Array.isArray(ex)) {
      executors.value = ex
      providerMap.value = {}
    } else {
      executors.value = ex.items || []
      providerMap.value = ex.providers || {}
    }
  } catch (e) {
    error.value = e?.message || String(e)
  } finally {
    loading.value = false
  }
}

onMounted(loadSummary)
</script>
