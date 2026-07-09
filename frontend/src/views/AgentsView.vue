<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useAgentStore } from '../stores/agent.store.js'
import { useChatStore } from '../stores/chat.store.js'
import { useToolStore } from '../stores/tool.store.js'
import { useWorkflowStore } from '../stores/workflow.store.js'
import { useCapabilitiesStore } from '../stores/capabilities.store.js'

const agentStore = useAgentStore()
const chatStore = useChatStore()
const toolStore = useToolStore()
const workflowStore = useWorkflowStore()
const capabilitiesStore = useCapabilitiesStore()

const runtimeLabels = {
  maf: 'Microsoft Agent Framework',
  azure: 'Azure (legacy)',
  stub: 'Stub (offline)'
}
const runtimeLabel = (kind) => runtimeLabels[kind] ?? kind
const runtimeOptions = computed(() =>
  capabilitiesStore.runtimes.map((kind) => ({ value: kind, label: runtimeLabel(kind) })))
const canEdit = computed(() => capabilitiesStore.agentEditingEnabled)
// The edit modal must still show a legacy runtime the backend reported even if
// it is no longer offered for new agents.
const editRuntimeOptions = computed(() => {
  const options = runtimeOptions.value
  if (editAgent.runtimeKind && !options.some((o) => o.value === editAgent.runtimeKind)) {
    return [...options, { value: editAgent.runtimeKind, label: runtimeLabel(editAgent.runtimeKind) }]
  }
  return options
})

const createOpen = ref(false)
const viewOpen = ref(false)
const viewAgent = ref(null)
const editAgent = reactive({ id: '', name: '', description: '', runtimeKind: 'maf', systemInstructions: '', temperature: 1.0, tools: [], workflows: [] })
// Edit modal tag inputs mirror the Create Agent UX
const editToolsTags = ref([])
const editWorkflowsTags = ref([])
const editInputs = reactive({ tools: '', workflows: '' })
const form = reactive({
  id: '',
  name: '',
  description: '',
  runtimeKind: 'maf',
  systemInstructions: '',
  temperature: 1.0,
  tools: '',
  workflows: ''
})

const resetForm = () => {
  form.id = ''
  form.name = ''
  form.description = ''
  form.runtimeKind = capabilitiesStore.defaultRuntime
  form.systemInstructions = ''
  form.temperature = 1.0
  form.tools = ''
  form.workflows = ''
}

const openCreate = () => {
  form.runtimeKind = capabilitiesStore.defaultRuntime
  createOpen.value = true
}

const registeredAgents = computed(() => agentStore.items)
const availableTools = computed(() => toolStore.toolItems.filter(t => t.isEnabled).map(t => t.id))
const availableWorkflows = computed(() => workflowStore.templates.map(t => t.id))
const hasFormatterSelected = computed(() => (toolsTags.value || []).includes('format_web_results'))
const hasAdvancedWorkflowSelected = computed(() => (workflowsTags.value || []).some(id => id.includes('advanced_web_results') || id.includes('deepresearch')))
const editHasFormatterSelected = computed(() => (editToolsTags.value || []).includes('format_web_results'))
const editHasAdvancedWorkflowSelected = computed(() => (editWorkflowsTags.value || []).some(id => id.includes('advanced_web_results') || id.includes('deepresearch')))
const openView = (agent) => {
  viewAgent.value = agent
  editAgent.id = agent.id
  editAgent.name = agent.name
  editAgent.description = agent.description
  editAgent.runtimeKind = agent.runtimeKind
  editAgent.systemInstructions = agent.systemInstructions
  editAgent.temperature = typeof agent.temperature === 'number' ? agent.temperature : 1.0
  editAgent.tools = [...(agent.tools || [])]
  editAgent.workflows = [...(agent.workflows || [])]
  // Initialize edit pickers/tags
  editToolsTags.value = [...(agent.tools || [])]
  editWorkflowsTags.value = [...(agent.workflows || [])]
  editInputs.tools = ''
  editInputs.workflows = ''
  viewOpen.value = true
}

const closeView = () => {
  viewOpen.value = false
  viewAgent.value = null
  editToolsTags.value = []
  editWorkflowsTags.value = []
  editInputs.tools = ''
  editInputs.workflows = ''
}

const saveView = async () => {
  // Merge tag UI plus comma-separated inputs and filter to enabled tools
  const enabledToolIds = new Set(availableTools.value)
  const mergedTools = Array.from(new Set([...(editToolsTags.value||[]), ...parseList(editInputs.tools)]))
    .filter(id => enabledToolIds.has(id))
  const mergedWorkflows = Array.from(new Set([...(editWorkflowsTags.value||[]), ...parseList(editInputs.workflows)]))

  const payload = {
    id: editAgent.id,
    name: editAgent.name,
    description: editAgent.description,
    runtimeKind: editAgent.runtimeKind,
    systemInstructions: editAgent.systemInstructions,
    temperature: editAgent.temperature,
    tools: mergedTools,
    workflows: mergedWorkflows
  }
  const updated = await agentStore.update(payload)
  if (updated) {
    await agentStore.load(true)
    await chatStore.loadAgents()
    closeView()
  }
}

const parseList = (value) =>
  value
    .split(',')
    .map((entry) => entry.trim())
    .filter((entry) => entry.length > 0)

const submit = async () => {
  if (!form.id.trim() || !form.name.trim()) {
    agentStore.createError = 'Agent id and name are required.'
    return
  }

  // Merge tag UI plus comma-separated inputs for robustness
  const enabledToolIds = new Set(availableTools.value)
  const mergedTools = Array.from(new Set([...(toolsTags.value||[]), ...parseList(form.tools)]))
    .filter(id => enabledToolIds.has(id))
  const payload = {
    id: form.id.trim(),
    name: form.name.trim(),
    description: form.description.trim(),
    runtimeKind: form.runtimeKind,
    systemInstructions: form.systemInstructions.trim(),
    temperature: Number.isFinite(form.temperature) ? Number(form.temperature) : undefined,
    tools: mergedTools,
    workflows: Array.from(new Set([...(workflowsTags.value||[]), ...parseList(form.workflows)]))
  }

  const created = await agentStore.create(payload)
  if (created) {
    createOpen.value = false
    resetForm()
    await agentStore.load(true)
    await chatStore.loadAgents()
  }
}

onMounted(async () => {
  await Promise.all([
    capabilitiesStore.load(),
    agentStore.load(),
    toolStore.loadTools(),
    workflowStore.loadTemplates()
  ])
})
const toolsTags = ref([])
const workflowsTags = ref([])

const addTagsFromInput = (input, listRef) => {
  const parts = String(input || '')
    .split(',')
    .map((p) => p.trim())
    .filter((p) => p.length > 0)
  if (parts.length) {
    const set = new Set(listRef.value)
    for (const p of parts) set.add(p)
    listRef.value = Array.from(set)
  }
}

const removeTag = (listRef, tag) => {
  listRef.value = listRef.value.filter((t) => t !== tag)
}

const onTemperatureInput = (e) => {
  const val = Number(e?.target?.value)
  if (Number.isFinite(val)) form.temperature = val
}

</script>

<template>
  <div class="space-y-6">
    <section class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h2 class="text-2xl font-semibold">Agents</h2>
        <p class="text-sm text-slate-400">{{ canEdit ? 'Manage agents hosted by the backend runtime.' : 'Agents hosted by the backend runtime (read-only).' }}</p>
      </div>
      <button v-if="canEdit" type="button" class="btn-primary px-4 py-2 rounded-lg flex items-center gap-2" @click="openCreate">
        <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
          <path stroke-linecap="round" stroke-linejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
        </svg>
        Create Agent
      </button>
    </section>

    <section class="rounded-xl border border-slate-800 bg-slate-900/60 p-5 space-y-4">
      <header class="flex items-center justify-between gap-3">
        <div>
          <h3 class="font-semibold text-lg text-slate-200">Registered Agents</h3>
          <p class="text-sm text-slate-400">Agents available for chat sessions and workflows.</p>
        </div>
        <button
          type="button"
          class="text-sm text-slate-400 hover:text-slate-200 transition"
          :disabled="agentStore.loading"
          @click="agentStore.load(true)"
        >
          Refresh
        </button>
      </header>

      <div v-if="agentStore.loading" class="text-sm text-slate-400">Loading agents…</div>
      <p v-else-if="agentStore.error" class="text-sm text-red-400">{{ agentStore.error }}</p>
      <p v-else-if="registeredAgents.length === 0" class="text-sm text-slate-400">
        No agents have been registered yet. Configure sample agents in <code class="rounded bg-slate-900/80 px-1.5 py-0.5 text-xs text-slate-300">Program.cs</code><template v-if="canEdit">
        or create a new agent below</template>.
      </p>
      <div v-else class="grid gap-3 md:grid-cols-3 xl:grid-cols-4">
        <article
          v-for="agent in registeredAgents"
          :key="agent.id"
          class="rounded-xl border border-slate-800 bg-slate-950/60 p-4 space-y-3 cursor-pointer hover:border-blue-500"
          @click="openView(agent)"
        >
          <header class="flex items-start justify-between gap-2">
            <div>
              <h4 class="text-lg font-semibold text-slate-100">{{ agent.name }}</h4>
              <p class="text-xs text-slate-500">{{ agent.id }}</p>
            </div>
            <span class="rounded bg-blue-500/10 px-2 py-1 text-[11px] uppercase tracking-wide text-blue-200">
              {{ agent.runtimeKind }}
            </span>
          </header>
          <p class="text-sm text-slate-300" v-if="agent.description">{{ agent.description }}</p>
          <div class="space-y-2 text-xs text-slate-400">
            <div v-if="agent.systemInstructions">
              <h5 class="font-semibold uppercase tracking-wide text-[10px] text-slate-500">Instructions</h5>
              <p class="mt-1 whitespace-pre-wrap">{{ agent.systemInstructions }}</p>
            </div>
            <div class="flex flex-wrap gap-1" v-if="agent.tools.length">
              <span class="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] uppercase tracking-wide text-slate-200" v-for="tool in agent.tools" :key="tool">
                {{ tool }}
              </span>
            </div>
            <p v-if="typeof agent.temperature === 'number'" class="text-[11px] text-slate-500">Temperature: {{ agent.temperature.toFixed(2) }}</p>
          </div>
        </article>
      </div>
    </section>

    <div v-if="viewOpen" class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/70 backdrop-blur-sm px-4">
      <div class="w-full max-w-4xl rounded-xl border border-slate-700 bg-slate-800 text-slate-50 shadow-2xl overflow-hidden">
        <header class="flex items-center justify-between p-6 border-b border-slate-700">
          <div>
            <h2 class="text-2xl font-extrabold text-slate-100">Agent Configuration</h2>
            <p class="text-slate-400 mt-1">Inspect the selected agent's configuration.</p>
          </div>
          <button type="button" class="text-slate-400 hover:text-slate-200" @click="closeView" aria-label="Close modal">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
              <path stroke-linecap="round" stroke-linejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </header>
        <fieldset class="p-8 space-y-4" :disabled="!canEdit">
          <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div>
              <p class="text-xs text-slate-400">Agent Id</p>
              <input v-model="editAgent.id" disabled class="w-full font-mono bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-slate-400" />
            </div>
            <div>
              <p class="text-xs text-slate-400">Display Name</p>
              <input v-model="editAgent.name" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-slate-100" />
            </div>
            <div>
              <p class="text-xs text-slate-400">Runtime</p>
              <select v-model="editAgent.runtimeKind" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-slate-100">
                <option v-for="opt in editRuntimeOptions" :key="`edit-rt-${opt.value}`" :value="opt.value">{{ opt.label }}</option>
              </select>
            </div>
            <div>
              <p class="text-xs text-slate-400">Temperature</p>
              <input type="number" step="0.1" min="0" max="2" v-model.number="editAgent.temperature" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-slate-100" />
            </div>
          </div>
          <div>
            <p class="text-xs text-slate-400">Description</p>
            <textarea v-model="editAgent.description" rows="3" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-slate-100"></textarea>
          </div>
          <div>
            <p class="text-xs text-slate-400">System Instructions</p>
            <textarea v-model="editAgent.systemInstructions" rows="5" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-slate-100"></textarea>
          </div>
          <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div>
              <span class="block mb-2 text-sm font-medium text-slate-300">Tools</span>
              <div class="flex flex-wrap items-center gap-2 bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 cursor-text">
                <span v-for="tag in editToolsTags" :key="`edit-tool-${tag}`" class="inline-flex items-center bg-slate-700 text-slate-300 px-3 py-1 rounded-md text-sm font-medium select-none">
                  {{ tag }}
                  <button type="button" class="ml-2 text-slate-400 hover:text-slate-100" @click="removeTag(editToolsTags, tag)" aria-label="Remove tool">×</button>
                </span>
                <input
                  v-model="editInputs.tools"
                  @keyup.enter.prevent="addTagsFromInput(editInputs.tools, editToolsTags); editInputs.tools = ''"
                  @keyup="(e)=>{ if(e.key===','){ addTagsFromInput(editInputs.tools, editToolsTags); editInputs.tools='' } }"
                  class="flex-grow bg-slate-900 border border-slate-700 rounded px-3 py-1 outline-none text-slate-50 min-w-[110px] placeholder:text-slate-400"
                  placeholder="Add a tool..." />
              </div>
              <p v-if="editHasFormatterSelected && editHasAdvancedWorkflowSelected" class="mt-2 text-xs text-amber-400">
                Heads up: <code>format_web_results</code> may overlap with advanced workflows that already format and summarize results. Consider using one or the other for clarity.
              </p>
              <p class="text-xs text-slate-500 mt-1">Press Enter or comma to add tools.</p>
              <div class="mt-2">
                <label class="block mb-1 text-xs text-slate-400">Pick from enabled tools</label>
                <select multiple class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-sm"
                        @change="(e)=>{ const sel=[...e.target.selectedOptions].map(o=>o.value); editToolsTags = Array.from(new Set([...(editToolsTags||[]), ...sel])) }">
                  <option v-for="id in availableTools" :key="`edit-at-${id}`" :value="id">{{ id }}</option>
                </select>
              </div>
            </div>
            <div>
              <span class="block mb-2 text-sm font-medium text-slate-300">Workflows <span class="ml-1 text-xs text-slate-500" title="Some workflows may require specific tools to be enabled.">(i)</span></span>
              <div class="flex flex-wrap items-center gap-2 bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 cursor-text">
                <span v-for="tag in editWorkflowsTags" :key="`edit-workflow-${tag}`" class="inline-flex items-center bg-slate-700 text-slate-300 px-3 py-1 rounded-md text-sm font-medium select-none">
                  {{ tag }}
                  <button type="button" class="ml-2 text-slate-400 hover:text-slate-100" @click="removeTag(editWorkflowsTags, tag)" aria-label="Remove workflow">×</button>
                </span>
                <input
                  v-model="editInputs.workflows"
                  @keyup.enter.prevent="addTagsFromInput(editInputs.workflows, editWorkflowsTags); editInputs.workflows = ''"
                  @keyup="(e)=>{ if(e.key===','){ addTagsFromInput(editInputs.workflows, editWorkflowsTags); editInputs.workflows='' } }"
                  class="flex-grow bg-slate-900 border border-slate-700 rounded px-3 py-1 outline-none text-slate-50 min-w-[110px] placeholder:text-slate-400"
                  placeholder="Add a workflow..." />
              </div>
              <p class="text-xs text-slate-500 mt-1">Press Enter or comma to add workflows.</p>
              <div class="mt-2">
                <label class="block mb-1 text-xs text-slate-400">Pick from available workflows</label>
                <select multiple class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-sm"
                        @change="(e)=>{ const sel=[...e.target.selectedOptions].map(o=>o.value); editWorkflowsTags = Array.from(new Set([...(editWorkflowsTags||[]), ...sel])) }">
                  <option v-for="id in availableWorkflows" :key="`edit-aw-${id}`" :value="id">{{ id }}</option>
                </select>
              </div>
            </div>
          </div>
        </fieldset>
        <div class="flex items-center justify-end p-6 bg-slate-900/50 border-t border-slate-700 gap-4">
          <button type="button" class="px-6 py-2.5 font-semibold text-slate-300 bg-transparent rounded-lg hover:bg-slate-700" @click="closeView">{{ canEdit ? 'Cancel' : 'Close' }}</button>
          <button v-if="canEdit" type="button" class="px-6 py-2.5 font-semibold text-white bg-sky-600 rounded-lg hover:bg-sky-500" @click="saveView" :disabled="agentStore.updating">{{ agentStore.updating ? 'Saving…' : 'Save' }}</button>
        </div>
      </div>
    </div>

    <section v-if="canEdit" class="rounded-xl border border-slate-800 bg-slate-900/40 p-5">
      <h3 class="font-semibold text-lg text-slate-200">Create Agents</h3>
      <ol class="mt-3 list-decimal list-inside space-y-2 text-sm text-slate-400">
        <li>Click the <strong>"Create Agent"</strong> button above to open the creation form.</li>
        <li>Fill in the agent details: ID, name, description, and system instructions.</li>
  <li>Configure tools and workflows using the picker dropdowns or comma-separated input.</li>
        <li>Adjust the temperature setting (0.0 for deterministic, 2.0 for creative responses).</li>
        <li>Click <strong>"Create Agent"</strong> to register your new agent for use in chat sessions.</li>
      </ol>
    </section>

    <div v-if="createOpen && canEdit" class="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/70 backdrop-blur-sm px-4">
      <div class="w-full max-w-4xl rounded-xl border border-slate-700 bg-slate-800 text-slate-50 shadow-2xl overflow-hidden">
        <header class="flex items-center justify-between p-6 border-b border-slate-700">
          <div>
            <h2 class="text-2xl font-extrabold text-slate-100">Create Agent</h2>
            <p class="text-slate-400 mt-1">Provide configuration for a new agent on the configured runtime.</p>
          </div>
          <button type="button" class="text-slate-400 hover:text-slate-200" @click="() => { createOpen = false; resetForm(); toolsTags = []; workflowsTags = []; agentStore.createError = null }" aria-label="Close modal">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
              <path stroke-linecap="round" stroke-linejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </header>

        <form class="p-8 space-y-8" @submit.prevent="submit">
          <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
            <label class="text-sm">
              <span class="block mb-2 text-slate-300">Agent ID</span>
              <input v-model="form.id" type="text" required placeholder="e.g., pirate_captain_007" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-4 py-2.5 text-slate-100 focus:ring-2 focus:ring-sky-500 focus:border-sky-500 outline-none" />
              <p class="text-xs text-slate-500 mt-1">Unique, lowercase, underscore allowed.</p>
            </label>
            <label class="text-sm">
              <span class="block mb-2 text-slate-300">Display Name</span>
              <input v-model="form.name" type="text" required placeholder="Agent Name" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-4 py-2.5 text-slate-100 focus:ring-2 focus:ring-sky-500 focus:border-sky-500 outline-none" />
            </label>
            <label class="text-sm">
              <span class="block mb-2 text-slate-300">Runtime</span>
              <select v-model="form.runtimeKind" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-4 py-2.5 text-slate-100 focus:ring-2 focus:ring-sky-500 focus:border-sky-500 outline-none appearance-none">
                <option v-for="opt in runtimeOptions" :key="`rt-${opt.value}`" :value="opt.value">{{ opt.label }}</option>
              </select>
              <p class="text-xs text-slate-500 mt-1">Choose where the agent will run.</p>
            </label>
            <div>
              <div class="flex justify-between items-center mb-2 select-none">
                <span class="block text-sm font-medium text-slate-300">Temperature</span>
                <span class="text-sm font-semibold bg-sky-500/20 text-sky-400 px-3 py-1 rounded-md">{{ form.temperature.toFixed(1) }}</span>
              </div>
              <input type="range" min="0" max="1" step="0.1" :value="form.temperature" @input="onTemperatureInput" class="w-full" />
            </div>
          </div>

          <div>
            <label class="text-sm">
              <span class="block mb-2 text-slate-300">System Instructions</span>
              <textarea v-model="form.systemInstructions" rows="5" placeholder="Tailor persona and constraints" class="w-full bg-slate-900 border border-slate-700 rounded-lg px-4 py-2.5 text-slate-100 focus:ring-2 focus:ring-sky-500 focus:border-sky-500 outline-none resize-none"></textarea>
            </label>
          </div>

          <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div>
              <span class="block mb-2 text-sm font-medium text-slate-300">Tools</span>
              <div class="flex flex-wrap items-center gap-2 bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 cursor-text">
                <span v-for="tag in toolsTags" :key="`tool-${tag}`" class="inline-flex items-center bg-slate-700 text-slate-300 px-3 py-1 rounded-md text-sm font-medium select-none">
                  {{ tag }}
                  <button type="button" class="ml-2 text-slate-400 hover:text-slate-100" @click="removeTag(toolsTags, tag)" aria-label="Remove tag">×</button>
                </span>
                <input v-model="form.tools" @keyup.enter.prevent="addTagsFromInput(form.tools, toolsTags); form.tools = ''" @keyup="(e)=>{ if(e.key===','){ addTagsFromInput(form.tools, toolsTags); form.tools=''} }" class="flex-grow bg-slate-900 border border-slate-700 rounded px-3 py-1 outline-none text-slate-50 min-w-[110px] placeholder:text-slate-400" placeholder="Add a tool..." />
              </div>
              <p v-if="hasFormatterSelected && hasAdvancedWorkflowSelected" class="mt-2 text-xs text-amber-400">
                Heads up: <code>format_web_results</code> may overlap with advanced workflows that already format and summarize results. Consider using one or the other for clarity.
              </p>
              <p class="text-xs text-slate-500 mt-1">Press Enter or comma to add tools.</p>
              <div class="mt-2">
                <label class="block mb-1 text-xs text-slate-400">Pick from enabled tools</label>
                <select multiple class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-sm"
                        @change="(e)=>{ const sel=[...e.target.selectedOptions].map(o=>o.value); toolsTags = Array.from(new Set([...(toolsTags||[]), ...sel])) }">
                  <option v-for="id in availableTools" :key="`at-${id}`" :value="id">{{ id }}</option>
                </select>
              </div>
            </div>
            <div>
              <span class="block mb-2 text-sm font-medium text-slate-300">Workflows <span class="ml-1 text-xs text-slate-500" title="Some workflows may require specific tools to be enabled.">(i)</span></span>
              <div class="flex flex-wrap items-center gap-2 bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 cursor-text">
                <span v-for="tag in workflowsTags" :key="`workflow-${tag}`" class="inline-flex items-center bg-slate-700 text-slate-300 px-3 py-1 rounded-md text-sm font-medium select-none">
                  {{ tag }}
                  <button type="button" class="ml-2 text-slate-400 hover:text-slate-100" @click="removeTag(workflowsTags, tag)" aria-label="Remove tag">×</button>
                </span>
                <input v-model="form.workflows" @keyup.enter.prevent="addTagsFromInput(form.workflows, workflowsTags); form.workflows = ''" @keyup="(e)=>{ if(e.key===','){ addTagsFromInput(form.workflows, workflowsTags); form.workflows=''} }" class="flex-grow bg-slate-900 border border-slate-700 rounded px-3 py-1 outline-none text-slate-50 min-w-[110px] placeholder:text-slate-400" placeholder="Add a workflow..." />
              </div>
              <p class="text-xs text-slate-500 mt-1">Press Enter or comma to add workflows.</p>
              <div class="mt-2">
                <label class="block mb-1 text-xs text-slate-400">Pick from available workflows</label>
                <select multiple class="w-full bg-slate-900 border border-slate-700 rounded-lg px-3 py-2 text-sm"
                        @change="(e)=>{ const sel=[...e.target.selectedOptions].map(o=>o.value); workflowsTags = Array.from(new Set([...(workflowsTags||[]), ...sel])) }">
                  <option v-for="id in availableWorkflows" :key="`aw-${id}`" :value="id">{{ id }}</option>
                </select>
              </div>
            </div>
          </div>

          <p v-if="agentStore.createError" class="text-sm text-red-400">{{ agentStore.createError }}</p>

          <div class="flex items-center justify-end p-6 bg-slate-900/50 border-t border-slate-700 gap-4 -mx-8 -mb-8 rounded-b-xl">
            <button type="button" class="px-6 py-2.5 font-semibold text-slate-300 bg-transparent rounded-lg hover:bg-slate-700" @click="() => { createOpen = false; resetForm(); toolsTags = []; workflowsTags = []; agentStore.createError = null }">Cancel</button>
            <button type="submit" class="px-6 py-2.5 font-semibold text-white bg-sky-600 rounded-lg hover:bg-sky-500" :disabled="agentStore.creating">{{ agentStore.creating ? 'Creating…' : 'Create Agent' }}</button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>
