<template>
  <div class="space-y-6">
    <section class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h2 class="text-2xl font-semibold">Tools</h2>
        <p class="text-sm text-slate-400">Manage function and API integrations your agents can invoke.</p>
      </div>
      <div class="flex items-center gap-2">
        <button
          type="button"
          class="px-4 py-2 rounded-lg border border-slate-700 text-slate-200 hover:border-slate-500 disabled:opacity-50 disabled:cursor-not-allowed"
          :disabled="toolLoading"
          @click="refresh"
        >
          <span v-if="toolLoading">Refreshing…</span>
          <span v-else>Refresh</span>
        </button>
        <button
          type="button"
          class="btn-primary px-4 py-2 rounded-lg flex items-center gap-2 disabled:opacity-50 disabled:cursor-not-allowed"
          :disabled="toolSaving"
          @click="toggleCreate(true)"
        >
          <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
            <path stroke-linecap="round" stroke-linejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
          </svg>
          <span v-if="toolSaving">Saving…</span>
          <span v-else>Register Tool</span>
        </button>
      </div>
    </section>

    <section v-if="showCreate" class="rounded-xl border border-slate-800 bg-slate-900/80 p-5">
      <header class="flex items-start justify-between gap-4">
        <div>
          <h3 class="text-lg font-semibold text-slate-100">Register a custom tool</h3>
          <p class="mt-1 text-sm text-slate-400">Provide the basics for the tool so agents can begin referencing it immediately.</p>
        </div>
        <button type="button" class="text-sm text-slate-400 hover:text-slate-200" @click="toggleCreate(false)">Cancel</button>
      </header>

      <form class="mt-4 space-y-4" @submit.prevent="submitCreate">
        <div class="grid gap-4 md:grid-cols-2">
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Tool ID
            <input
              v-model="createForm.id"
              type="text"
              required
              autocomplete="off"
              class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
              placeholder="e.g. web-search"
            />
          </label>
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Display name
            <input
              v-model="createForm.name"
              type="text"
              required
              autocomplete="off"
              class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
              placeholder="Web Search"
            />
          </label>
        </div>

        <div class="grid gap-4 md:grid-cols-2">
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Category
            <select
              v-model="createForm.category"
              class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
            >
              <option value="tools">Tool</option>
            </select>
          </label>
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Capability
            <select
              v-model="createForm.capability"
              class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
            >
              <option value="function">Function calling</option>
              <option value="search">Search &amp; retrieval</option>
              <option value="code-interpreter">Code interpreter</option>
              <option value="web">Web grounding</option>
              <option value="mcp">Remote MCP server</option>
              <option value="openapi">OpenAPI action group</option>
              <option value="custom">Custom</option>
            </select>
          </label>
        </div>

        <div class="grid gap-4 md:grid-cols-2">
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Provider
            <select
              v-model="createForm.provider"
              class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
            >
              <option value="generic">Generic</option>
              <option value="azure">Azure AI Foundry</option>
              <option value="openai">OpenAI</option>
              <option value="anthropic">Anthropic</option>
              <option value="bedrock">Amazon Bedrock</option>
              <option value="google">Google</option>
            </select>
          </label>
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Timeout (ms)
            <input
              v-model="createForm.timeout"
              type="number"
              min="0"
              class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
              placeholder="Optional"
            />
          </label>
        </div>

        <label class="flex flex-col gap-1 text-sm text-slate-300">
          Description
          <textarea
            v-model="createForm.description"
            rows="3"
            class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none"
            placeholder="What does this tool do?"
          ></textarea>
        </label>

        <label class="flex flex-col gap-1 text-sm text-slate-300">
          JSON schema / configuration
          <textarea
            v-model="createForm.schema"
            rows="4"
            class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100 focus:border-blue-500 focus:outline-none font-mono text-xs"
            placeholder="Paste function parameters schema or provider-specific settings"
          ></textarea>
          <span class="text-xs text-slate-500">Stored with the tool metadata so runtime adapters can hydrate the provider-specific tool definition.</span>
        </label>

        <div class="space-y-3">
          <div class="flex items-center justify-between">
            <h4 class="text-sm font-semibold text-slate-200">Metadata</h4>
            <button type="button" class="text-xs text-blue-400 hover:text-blue-300" @click="addMetadataEntry">Add field</button>
          </div>
          <div v-if="metadataFields.length === 0" class="text-xs text-slate-500">No custom metadata fields yet.</div>
          <div v-for="(entry, index) in metadataFields" :key="index" class="grid gap-2 md:grid-cols-[1fr_auto] md:items-center">
            <div class="grid gap-2 md:grid-cols-2">
              <input
                v-model="entry.key"
                type="text"
                placeholder="key"
                class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-slate-100 focus:border-blue-500 focus:outline-none"
              />
              <input
                v-model="entry.value"
                type="text"
                placeholder="value"
                class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-xs text-slate-100 focus:border-blue-500 focus:outline-none"
              />
            </div>
            <button
              type="button"
              class="text-xs text-red-400 hover:text-red-300"
              @click="removeMetadataEntry(index)"
            >
              Remove
            </button>
          </div>
          <p class="text-xs text-slate-500">Use metadata to capture provider-specific knobs like <code>actionGroup</code>, <code>vectorStoreId</code>, or <code>endpoint</code>.</p>
        </div>

        <p v-if="createError" class="text-sm text-red-300">{{ createError }}</p>

        <div class="flex items-center gap-3">
          <button
            type="submit"
            class="btn-primary px-4 py-2 rounded-lg disabled:opacity-50 disabled:cursor-not-allowed"
            :disabled="toolSaving"
          >
            <span v-if="toolSaving">Registering…</span>
            <span v-else>Register Tool</span>
          </button>
          <button type="button" class="text-sm text-slate-400 hover:text-slate-200" @click="resetCreate">Reset</button>
        </div>
      </form>
    </section>

    <section class="rounded-xl border border-slate-800 bg-slate-900/60 p-5">
      <div class="flex items-start justify-between gap-3">
        <div>
          <h3 class="font-semibold text-lg text-slate-200">Available tools</h3>
          <p class="text-sm text-slate-400 mt-1">
            Tool definitions sync automatically from the backend catalog. Use metadata to distinguish capabilities (function calling, HTTP, etc.).
          </p>
        </div>
        <div v-if="hasAnyTools" class="text-xs text-slate-400 space-y-0.5 text-right">
          <div class="uppercase tracking-wide">{{ totalDefinitions }} definitions</div>
          <div>{{ enabledCount }} enabled</div>
        </div>
      </div>

      <div v-if="toolLoading" class="mt-4 text-sm text-slate-400">Loading catalog…</div>

      <div v-else-if="toolError" class="mt-4 rounded-lg border border-red-500/40 bg-red-900/40 p-4 text-sm text-red-200">
        <p class="font-medium">Unable to load tools</p>
        <p class="mt-2">{{ toolError }}</p>
        <button type="button" class="mt-3 px-3 py-1.5 rounded-lg bg-red-500/20 text-red-100 hover:bg-red-500/30" @click="refresh">Try again</button>
      </div>

      <div v-else-if="!hasAnyTools" class="mt-4 text-sm text-slate-400">
        No tools have been configured yet. Publish tool metadata through your backend to surface them here. Tools can represent function calling, OpenAPI operations,
        or custom connectors depending on your scenario.
      </div>

      <div v-else class="mt-6 space-y-10">
        <div v-if="toolItems.length" class="space-y-4">
          <header class="flex items-center justify-between text-slate-300">
            <h4 class="text-base font-semibold">Runtime tools</h4>
            <span class="text-xs uppercase tracking-wide text-slate-500">tools</span>
          </header>
          <ul class="grid gap-3 sm:grid-cols-2 divide-y-0 overflow-hidden">
            <li
              v-for="tool in toolItems"
              :key="tool.id"
              class="rounded-xl border border-slate-800 bg-slate-950/60 p-4 space-y-2 cursor-pointer hover:border-blue-500"
              @click="openDetail(tool)"
            >
              <div class="min-w-0 space-y-2">
                <div class="flex flex-wrap items-center gap-2 text-xs">
                  <span class="rounded-full bg-slate-800/80 px-2 py-0.5 uppercase tracking-wide text-slate-300">{{ categoryLabel(tool.category) }}</span>
                  <span :class="statusClasses(tool.isEnabled)">{{ tool.isEnabled ? 'Enabled' : 'Disabled' }}</span>
                </div>
                <h5 class="text-base font-semibold text-slate-100">{{ tool.name }}</h5>
                <p class="text-sm text-slate-300" v-if="tool.description">{{ tool.description }}</p>
                <p class="text-sm text-slate-500 italic" v-else>No description provided.</p>
                <!-- Removed 'Used by' to simplify UI; enable/disable controlled directly -->
                <div v-if="toolMetadataEntries(tool).length" class="flex flex-wrap gap-2 text-xs text-slate-300">
                  <template v-for="entry in toolMetadataEntries(tool)" :key="entry[0]">
                    <span class="rounded-full bg-slate-800/70 px-2 py-0.5">
                      <span class="font-medium text-slate-200">{{ entry[0] }}:</span>
                      <span class="ml-1 text-slate-300">{{ entry[1] }}</span>
                    </span>
                  </template>
                </div>
              </div>
              <div class="flex items-center justify-between">
                <code class="select-all rounded-lg bg-slate-900 px-2 py-1 text-xs text-slate-400">{{ tool.id }}</code>
                <label class="inline-flex items-center gap-2 text-xs">
                  <input type="checkbox" :checked="tool.isEnabled" @change.stop="(e)=>toggleTool(tool, e.target.checked)" />
                  <span>Enabled</span>
                </label>
              </div>
            </li>
          </ul>
        </div>

        
      </div>
    </section>
    <section class="rounded-xl border border-slate-800 bg-slate-900/40 p-5">
      <details class="group">
        <summary class="cursor-pointer list-none">
          <div class="flex items-center justify-between">
            <h3 class="font-semibold text-lg text-slate-200">How to create a tool</h3>
            <span class="text-slate-400 group-open:rotate-180 transition">⌄</span>
          </div>
        </summary>
        <ol class="mt-3 list-decimal list-inside space-y-2 text-sm text-slate-300">
          <li>Click “Register Tool” and provide an id, name, category (tools), and description.</li>
          <li>Select a capability and provider; add relevant metadata (e.g., schema, endpoint, timeout).</li>
          <li>Submit to save. The tool appears in the list. Assign it to agents via the Agents page.</li>
          <li>Include a parameters schema and wire an executor in your backend runtime as needed.</li>
          <li>Use the Playground to test agent invocations using your newly registered tools.</li>
        </ol>
      </details>
    </section>

    <div v-if="detailOpen" class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/70 backdrop-blur-sm px-4">
      <div class="w-full max-w-4xl rounded-xl border border-slate-700 bg-slate-800 text-slate-50 shadow-2xl overflow-hidden">
        <header class="flex items-center justify-between p-6 border-b border-slate-700">
          <div>
            <h2 class="text-2xl font-extrabold text-slate-100">Tool Configuration</h2>
            <p class="text-slate-400 mt-1">Inspect the selected tool or function configuration.</p>
          </div>
          <button type="button" class="text-slate-400 hover:text-slate-200" @click="closeDetail" aria-label="Close modal">✕</button>
        </header>
        <div class="p-8 space-y-6">
          <div class="grid gap-4 md:grid-cols-2">
            <label class="flex flex-col gap-1 text-sm text-slate-300">
              Tool ID
              <input :value="detailItem?.id" disabled class="rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-slate-400" />
            </label>
            <label class="flex flex-col gap-1 text-sm text-slate-300">
              Name
              <input v-model="editForm.name" class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100" />
            </label>
          </div>
          <label class="flex flex-col gap-1 text-sm text-slate-300">
            Description
            <textarea v-model="editForm.description" rows="3" class="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-slate-100"></textarea>
          </label>
          <div class="flex items-center justify-between">
            <span class="text-sm text-slate-300">Enabled</span>
            <input type="checkbox" v-model="editForm.isEnabled" />
          </div>
        </div>
        <div class="flex items-center justify-end p-6 bg-slate-900/50 border-t border-slate-700 gap-4">
          <button type="button" class="px-6 py-2.5 font-semibold text-slate-300 bg-transparent rounded-lg hover:bg-slate-700" @click="closeDetail">Cancel</button>
          <button type="button" class="px-6 py-2.5 font-semibold text-white bg-sky-600 rounded-lg hover:bg-sky-500" @click="saveDetail">Save</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { storeToRefs } from 'pinia'
import { useToolStore } from '../stores/tool.store.js'
import { api } from '../services/api.service.js'

const toolStore = useToolStore()
const { toolItems, loading, error, saving } = storeToRefs(toolStore)

const hasAnyTools = computed(() => toolItems.value.length > 0)
const totalDefinitions = computed(() => toolItems.value.length)
const enabledCount = computed(() => toolStore.enabledCount)

const toolLoading = computed(() => loading.value)
const toolError = computed(() => error.value)
const toolSaving = computed(() => saving.value)

const showCreate = ref(false)
const createForm = reactive({
  id: '',
  name: '',
  description: '',
  category: 'tools',
  capability: 'function',
  provider: 'generic',
  timeout: '',
  schema: ''
})
const metadataFields = ref([{ key: 'type', value: 'function' }])
const createError = ref(null)
const detailOpen = ref(false)
const detailItem = ref(null)
const editForm = reactive({ id: '', name: '', description: '', isEnabled: false })

onMounted(() => {
  toolStore.loadTools()
})

const refresh = () => {
  toolStore.loadTools(true)
}

const toggleCreate = (open) => {
  showCreate.value = open
  if (!open) {
    resetCreate()
  }
}

const resetCreate = () => {
  createForm.id = ''
  createForm.name = ''
  createForm.description = ''
  createForm.category = 'tools'
  createForm.capability = 'function'
  createForm.provider = 'generic'
  createForm.timeout = ''
  createForm.schema = ''
  createError.value = null
  metadataFields.value = [{ key: 'type', value: createForm.capability }]
}

watch(
  () => createForm.capability,
  (value) => {
    const existing = metadataFields.value.find((entry) => entry.key === 'type')
    if (existing) {
      existing.value = value
    } else {
      metadataFields.value.unshift({ key: 'type', value })
    }
  }
)

const submitCreate = async () => {
  createError.value = null
  const id = createForm.id.trim()
  const name = createForm.name.trim()
  if (!id || !name) {
    createError.value = 'Provide both an id and a display name.'
    return
  }

  try {
    const metadata = buildMetadata()
    await toolStore.registerTool({
      id,
      name,
      description: createForm.description.trim() || undefined,
      category: createForm.category,
      metadata
    })
    toggleCreate(false)
  } catch (error) {
    createError.value = error instanceof Error ? error.message : String(error)
  }
}

const toolMetadataEntries = (tool) => Object.entries(tool.metadata ?? {})
const categoryLabel = (category) => {
  if (!category || typeof category !== 'string') {
    return 'Tool'
  }
  const trimmed = category.trim()
  if (!trimmed) {
    return 'Tool'
  }
  return trimmed.charAt(0).toUpperCase() + trimmed.slice(1)
}

const statusClasses = (enabled) =>
  enabled
    ? 'rounded-full bg-emerald-500/20 px-2 py-0.5 text-xs font-medium text-emerald-300'
    : 'rounded-full bg-slate-800/80 px-2 py-0.5 text-xs font-medium text-slate-400'

// removed agentNames: no longer showing 'Used by'

const buildMetadata = () => {
  const meta = {}
  const capability = createForm.capability.trim()
  meta.capability = capability
  meta.provider = createForm.provider.trim()
  if (createForm.timeout.trim()) {
    meta.timeout = createForm.timeout.trim()
  }
  if (createForm.schema.trim()) {
    meta.schema = createForm.schema.trim()
  }

  metadataFields.value
    .filter((entry) => entry.key.trim() && entry.value.trim())
    .forEach((entry) => {
      meta[entry.key.trim()] = entry.value.trim()
    })

  return meta
}

const addMetadataEntry = () => {
  metadataFields.value.push({ key: '', value: '' })
}

const removeMetadataEntry = (index) => {
  metadataFields.value.splice(index, 1)
}

const openDetail = (item) => {
  detailItem.value = item
  editForm.id = item.id
  editForm.name = item.name
  editForm.description = item.description
  editForm.isEnabled = !!item.isEnabled
  detailOpen.value = true
}

const closeDetail = () => {
  detailOpen.value = false
  detailItem.value = null
}

const toggleTool = async (tool, enabled) => {
  try {
    const updated = await api.updateTool({ id: tool.id, isEnabled: !!enabled })
    // merge back into store items
    const idx = toolStore.items.findIndex(t => t.id === tool.id)
    if (idx >= 0) toolStore.items[idx] = { ...toolStore.items[idx], isEnabled: updated.isEnabled }
  } catch (e) {
    alert(e?.message || 'Failed to update tool')
  }
}

const saveDetail = async () => {
  try {
    const updated = await api.updateTool({ id: editForm.id, name: editForm.name, description: editForm.description, isEnabled: !!editForm.isEnabled })
    const idx = toolStore.items.findIndex(t => t.id === updated.id)
    if (idx >= 0) toolStore.items[idx] = { ...toolStore.items[idx], name: updated.name, description: updated.description, isEnabled: updated.isEnabled }
    closeDetail()
  } catch (e) {
    alert(e?.message || 'Failed to save tool')
  }
}
</script>
