<script setup>
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useWorkflowStore } from '../stores/workflow.store.js'
import { renderWorkflowDiagram } from '../utils/workflowDiagramRenderer.js'

const workflowStore = useWorkflowStore()
const workflowId = ref('')
const categories = computed(() => workflowStore.categories)
const catalogLoading = computed(() => workflowStore.loading)
const catalogError = computed(() => workflowStore.catalogError)
const previewLoading = computed(() => workflowStore.previewLoading)
const previewError = computed(() => workflowStore.previewError)
const selectedTemplate = computed(() => workflowStore.templates.find((item) => item.id === workflowId.value) ?? null)

const diagramSource = ref('')
const renderedDiagram = ref('')
const renderError = ref(null)
const definitionSource = ref('')
const definitionType = ref('yaml')
const tags = ref([])
const collapsedCategories = ref(new Set())
const creatingWorkflow = ref(false)
const createError = ref(null)
const createSuccess = ref(null)

const fetchVisualization = async () => {
  if (!workflowId.value) {
    await workflowStore.loadPreview('')
    return
  }
  await workflowStore.loadPreview(workflowId.value)
}

const handleSelectTemplate = async (template) => {
  if (!template?.id) return
  workflowId.value = template.id
  createError.value = null
  createSuccess.value = null
  await fetchVisualization()
}

const renderDiagram = async () => {
  renderError.value = null
  renderedDiagram.value = ''
  if (!diagramSource.value) {
    renderError.value = 'Provide Mermaid DSL to render the workflow diagram.'
    return
  }
  try {
    renderedDiagram.value = renderWorkflowDiagram(diagramSource.value)
  } catch (error) {
    renderError.value = error instanceof Error ? error.message : String(error)
  }
}

const handleCreateWorkflow = async () => {
  createError.value = null
  createSuccess.value = null

  const id = workflowId.value?.trim()
  if (!id) {
    createError.value = 'Provide a workflow id before creating.'
    return
  }

  const definition = definitionSource.value ?? ''
  if (!definition.trim()) {
    createError.value = 'Provide a workflow definition before creating.'
    return
  }

  creatingWorkflow.value = true
  try {
    const payload = {
      id,
      name: selectedTemplate.value?.name ?? id,
      description: selectedTemplate.value?.description ?? '',
      category: selectedTemplate.value?.category ?? 'custom',
      definition,
      definitionType: definitionType.value ?? 'yaml',
      diagram: diagramSource.value ?? '',
      diagramType: workflowStore.previewDiagramType ?? 'mermaid',
      tags: Array.isArray(tags.value) ? tags.value : []
    }

    const created = await workflowStore.createWorkflow(payload)
    workflowId.value = created.id
    createSuccess.value = `Workflow "${created.name}" saved.`
    await fetchVisualization()
  } catch (error) {
    createError.value = error instanceof Error ? error.message : String(error)
  } finally {
    creatingWorkflow.value = false
  }
}

const toggleCategory = (key) => {
  const next = new Set(collapsedCategories.value)
  if (next.has(key)) {
    next.delete(key)
  } else {
    next.add(key)
  }
  collapsedCategories.value = next
}

onMounted(async () => {
  await workflowStore.loadTemplates()
  if (workflowStore.templates.length > 0 && !workflowId.value) {
    workflowId.value = workflowStore.templates[0].id
    await fetchVisualization()
  }
})

watch(
  () => workflowStore.templates,
  async (templates) => {
    if (!Array.isArray(templates) || templates.length === 0) {
      workflowId.value = ''
      diagramSource.value = ''
      definitionSource.value = ''
      renderedDiagram.value = ''
      createSuccess.value = null
      return
    }
    const hasSelection = templates.some((template) => template.id === workflowId.value)
    if (!hasSelection) {
      workflowId.value = templates[0].id
      await fetchVisualization()
    } else if (workflowStore.previewId !== workflowId.value) {
      await fetchVisualization()
    }
  },
  { deep: false }
)

watch(
  () => workflowStore.previewDiagram,
  async (value) => {
    diagramSource.value = value ?? ''
    await nextTick()
    if (diagramSource.value) {
      await renderDiagram()
    }
  }
)

watch(
  () => workflowStore.previewDefinition,
  (value) => {
    definitionSource.value = value ?? ''
  }
)

watch(
  () => workflowStore.previewDefinitionType,
  (value) => {
    definitionType.value = value ?? 'yaml'
  }
)

watch(
  () => workflowStore.previewTags,
  (value) => {
    tags.value = Array.isArray(value) ? value : []
  }
)
</script>

<template>
  <div class="space-y-6">
    <section class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h2 class="text-2xl font-semibold">Workflows</h2>
        <p class="text-sm text-slate-400">Design, test, and observe your agent workflows.</p>
      </div>
      <div class="flex items-center gap-2">
        <button
          type="button"
          class="px-4 py-2 rounded-lg border border-slate-700 text-slate-200 hover:border-slate-500 disabled:opacity-50 disabled:cursor-not-allowed"
          :disabled="previewLoading"
          @click="fetchVisualization"
        >
          Refresh from template
        </button>
        <button
          type="button"
          class="btn-primary px-4 py-2 rounded-lg flex items-center gap-2 disabled:opacity-50 disabled:cursor-not-allowed"
          :disabled="creatingWorkflow || !diagramSource || !definitionSource"
          @click="handleCreateWorkflow"
        >
          <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
            <path stroke-linecap="round" stroke-linejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
          </svg>
          {{ creatingWorkflow ? 'Creating...' : 'Create Workflow' }}
        </button>
      </div>
    </section>

    <section class="grid gap-5 lg:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]">
      <div class="rounded-xl border border-slate-800 bg-slate-900/60 p-5 space-y-4">
        <header class="flex items-center justify-between gap-3">
          <div>
            <h3 class="font-semibold text-lg text-slate-200">Workflow Catalog</h3>
            <p class="text-sm text-slate-400">Select a template to inspect its structure and preview the generated diagram.</p>
          </div>
          <button
            type="button"
            class="text-sm text-slate-400 hover:text-slate-200 transition"
            :disabled="catalogLoading"
            @click="workflowStore.loadTemplates(true)"
          >
            Refresh
          </button>
        </header>

        <div v-if="catalogLoading" class="text-sm text-slate-400">Loading workflow templates...</div>
        <div v-else-if="catalogError" class="text-sm text-red-400">{{ catalogError }}</div>
        <div v-else-if="workflowStore.templates.length === 0" class="text-sm text-slate-400">
          Add workflow YAML files to <code class="rounded bg-slate-950/70 px-1 py-0.5 text-xs">workflow-samples</code> or register workflows via your backend to populate the catalog.
        </div>
        <div v-else class="space-y-4">
          <div v-for="category in categories" :key="category.key" class="space-y-2">
            <button
              type="button"
              class="flex w-full items-center justify-between rounded-lg border border-slate-800 bg-slate-900/70 px-3 py-2 text-left transition hover:border-blue-500"
              @click="toggleCategory(category.key)"
            >
              <div>
                <h4 class="text-sm font-semibold text-slate-200">{{ category.key }}</h4>
                <p class="text-xs text-slate-500">{{ category.items.length }} templates</p>
              </div>
              <svg
                xmlns="http://www.w3.org/2000/svg"
                class="h-4 w-4 text-slate-400 transition"
                :class="collapsedCategories.has(category.key) ? 'rotate-180' : ''"
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
                stroke-width="1.5"
              >
                <path stroke-linecap="round" stroke-linejoin="round" d="M5.25 15l6-6 6 6" />
              </svg>
            </button>
            <ul v-if="!collapsedCategories.has(category.key)" class="space-y-2">
              <li
                v-for="template in category.items"
                :key="template.id"
                :class="[
                  'rounded-lg border px-3 py-2 transition hover:border-blue-500 hover:bg-slate-900/70',
                  workflowId === template.id ? 'border-blue-500 bg-slate-900/80 shadow-inner shadow-blue-500/20' : 'border-slate-800'
                ]"
              >
                <button type="button" class="flex w-full flex-col text-left gap-1" @click="handleSelectTemplate(template)">
                  <div class="flex items-center justify-between gap-3">
                    <span class="text-sm font-medium text-slate-100">{{ template.name }}</span>
                    <span class="rounded bg-slate-950/70 px-2 py-0.5 text-[11px] text-slate-400">{{ template.sourceType }}</span>
                  </div>
                  <span class="text-xs text-slate-400" v-if="template.description">{{ template.description }}</span>
                  <span class="text-[11px] text-slate-500">{{ template.sourcePath }}</span>
                  <div class="flex flex-wrap items-center gap-1 mt-1">
                    <span
                      v-for="tag in template.tags"
                      :key="tag"
                      class="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] uppercase tracking-wide text-slate-300"
                    >
                      {{ tag }}
                    </span>
                  </div>
                </button>
              </li>
            </ul>
          </div>
        </div>
      </div>

      <div class="rounded-xl border border-slate-800 bg-slate-900/60 p-5 space-y-4">
        <header class="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h3 class="font-semibold text-lg text-slate-200">Workflow Visualizer</h3>
            <p class="text-sm text-slate-400">Edit the Mermaid diagram or definition, then render to preview before creating a workflow.</p>
          </div>
          <form class="flex flex-wrap items-center gap-3" @submit.prevent="renderDiagram">
            <input
              v-model="workflowId"
              type="text"
              placeholder="workflow-id"
              class="w-56 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 bg-white text-gray-900 border border-gray-300"
            />
            <button
              type="submit"
              class="btn-secondary px-4 py-2 rounded-lg text-sm flex items-center gap-2 disabled:opacity-50 disabled:cursor-not-allowed"
              :disabled="previewLoading || !workflowId"
            >
              <svg xmlns="http://www.w3.org/2000/svg" class="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" stroke-width="1.5">
                <path stroke-linecap="round" stroke-linejoin="round" d="M4.5 19.5l15-15m0 0H8.25m11.25 0V15.75" />
              </svg>
              {{ previewLoading ? 'Loading...' : 'Render' }}
            </button>
          </form>
        </header>

        <div class="space-y-3">
          <div v-if="selectedTemplate" class="flex flex-wrap items-center gap-2 text-xs text-slate-400">
            <span class="rounded bg-blue-500/10 px-2 py-1 text-blue-200">{{ selectedTemplate.category }}</span>
            <span class="rounded bg-slate-950/70 px-2 py-1">{{ selectedTemplate.sourceType }}</span>
            <span class="text-slate-500">{{ selectedTemplate.sourcePath }}</span>
          </div>
          <div class="flex flex-wrap items-center gap-2" v-if="tags.length">
            <span v-for="tag in tags" :key="tag" class="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] uppercase tracking-wide text-slate-300">
              {{ tag }}
            </span>
          </div>
          <p v-if="previewError" class="text-sm text-red-400">{{ previewError }}</p>
          <p v-else-if="!diagramSource && !previewLoading" class="text-sm text-slate-500">Select a template to load its diagram and definition.</p>

          <p v-if="createError" class="text-sm text-red-400">{{ createError }}</p>
          <p v-else-if="createSuccess" class="text-sm text-emerald-400">{{ createSuccess }}</p>

          <section class="space-y-4">
            <div class="space-y-2">
              <label class="text-xs font-semibold uppercase tracking-wide text-slate-400">Mermaid Diagram</label>
              <textarea
                v-model="diagramSource"
                class="h-48 w-full resize-y rounded-lg border border-gray-300 bg-white px-3 py-2 text-xs font-mono text-gray-900 focus:outline-none focus:ring-2 focus:ring-blue-500"
              ></textarea>
              <p v-if="renderError" class="text-xs text-red-400">{{ renderError }}</p>
              <div v-if="renderedDiagram" class="rounded-lg border border-gray-300 bg-white p-3 overflow-auto text-gray-900" v-html="renderedDiagram"></div>
            </div>
            <div class="space-y-2">
              <label class="text-xs font-semibold uppercase tracking-wide text-slate-400">Definition ({{ definitionType }})</label>
              <textarea
                v-model="definitionSource"
                class="h-64 w-full resize-y rounded-lg border border-gray-300 bg-white px-3 py-2 text-xs font-mono text-gray-900 focus:outline-none focus:ring-2 focus:ring-blue-500"
              ></textarea>
            </div>
          </section>
        </div>
      </div>
    </section>
  </div>
</template>
