import { defineStore } from 'pinia'
import { api } from '../services/api.service.js'

const normaliseCategory = (value) => (value ?? 'tools').toLowerCase()

export const useToolStore = defineStore('tools', {
  state: () => ({
    items: [],
    loading: false,
    saving: false,
    error: null,
    lastFetched: 0
  }),
  getters: {
    toolItems: (state) => state.items.filter((item) => normaliseCategory(item.category) === 'tools'),
    hasLoaded: (state) => state.lastFetched > 0,
    enabledCount: (state) => state.items.filter((item) => item.isEnabled).length
  },
  actions: {
    async loadTools(force = false) {
      if (this.loading) {
        return
      }

      if (!force && this.items.length > 0) {
        return
      }

      this.loading = true
      this.error = null

      try {
        const response = await api.getTools()
        const rawItems = Array.isArray(response) ? response : []
        const sanitised = rawItems.map((item) => normaliseTool(item))

        this.items = sortTools(sanitised)
        this.lastFetched = Date.now()
      } catch (error) {
        this.error = error instanceof Error ? error.message : String(error)
      } finally {
        this.loading = false
      }
    },

    async registerTool(payload) {
      if (this.saving) {
        return null
      }

      this.saving = true
      try {
        const created = await api.registerTool(payload)
        const tool = normaliseTool(created)
        const existingWithoutNew = this.items.filter((item) => item.id !== tool.id)
        this.items = sortTools([...existingWithoutNew, tool])
        this.lastFetched = Date.now()
        return tool
      } catch (error) {
        const message = error instanceof Error ? error.message : String(error)
        this.error = message
        throw error
      } finally {
        this.saving = false
      }
    }
  }
})

function normaliseMetadata(metadata) {
  if (!metadata || typeof metadata !== 'object') {
    return {}
  }

  return Object.fromEntries(
    Object.entries(metadata)
      .filter(([key, value]) => typeof key === 'string' && key.length > 0 && typeof value === 'string' && value.length > 0)
      .map(([key, value]) => [key, value])
  )
}

function normaliseTool(raw) {
  const id = raw?.id ?? ''
  const category = raw?.category ?? 'tools'
  const enabledAgents = Array.isArray(raw?.enabledAgents)
    ? dedupeAgents(raw.enabledAgents)
    : []

  return {
    id,
    name: raw?.name ?? (id ? id : 'Unnamed tool'),
    description: raw?.description ?? '',
    category,
    metadata: normaliseMetadata(raw?.metadata),
    enabledAgents,
    isEnabled: typeof raw?.isEnabled === 'boolean' ? raw.isEnabled : enabledAgents.length > 0
  }
}

function dedupeAgents(rawAgents) {
  const map = new Map()
  for (const agent of rawAgents) {
    const agentId = agent?.id
    if (!agentId) continue
    const agentName = agent?.name ?? agentId
    map.set(agentId.toLowerCase(), { id: agentId, name: agentName })
  }
  return Array.from(map.values()).sort((a, b) => a.name.localeCompare(b.name))
}

function sortTools(items) {
  return [...items].sort((a, b) => {
    const categoryCompare = normaliseCategory(a.category).localeCompare(normaliseCategory(b.category))
    if (categoryCompare !== 0) {
      return categoryCompare
    }
    return a.name.localeCompare(b.name)
  })
}
