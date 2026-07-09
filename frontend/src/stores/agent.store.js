import { defineStore } from 'pinia'
import { api } from '../services/api.service.js'
import { useCapabilitiesStore } from './capabilities.store.js'

export const useAgentStore = defineStore('agent-directory', {
  state: () => ({
    items: [],
    loading: false,
    error: null,
    creating: false,
    createError: null,
    updating: false,
    updateError: null
  }),
  actions: {
    async load(force = false) {
      if (this.loading) {
        return
      }
      if (!force && this.items.length > 0) {
        return
      }
      this.loading = true
      this.error = null
      try {
        const response = await api.getAgents()
        const defaultRuntime = useCapabilitiesStore().defaultRuntime
        const agents = Array.isArray(response) ? response : []
        this.items = agents.map((item) => ({
          id: item?.id,
          name: item?.name ?? item?.id ?? 'Agent',
          description: item?.description ?? '',
          runtimeKind: item?.runtimeKind ?? defaultRuntime,
          systemInstructions: item?.systemInstructions ?? '',
          temperature: typeof item?.temperature === 'number' ? item.temperature : null,
          tools: Array.isArray(item?.tools) ? item.tools : [],
          workflows: Array.isArray(item?.workflows) ? item.workflows : [],
          capabilities: Array.isArray(item?.capabilities) ? item.capabilities : []
        }))
      } catch (error) {
        this.error = error instanceof Error ? error.message : String(error)
      } finally {
        this.loading = false
      }
    },
    async create(payload) {
      if (this.creating) {
        return null
      }
      this.creating = true
      this.createError = null
      try {
        const agent = await api.createAgent(payload)
        if (agent?.id) {
          const idx = this.items.findIndex((item) => item.id === agent.id)
          const entry = {
            id: agent.id,
            name: agent.name ?? agent.id,
            description: agent.description ?? '',
            runtimeKind: agent.runtimeKind ?? useCapabilitiesStore().defaultRuntime,
            systemInstructions: agent.systemInstructions ?? '',
            temperature: typeof agent.temperature === 'number' ? agent.temperature : null,
            tools: Array.isArray(agent.tools) ? agent.tools : [],
            workflows: Array.isArray(agent.workflows) ? agent.workflows : [],
            capabilities: Array.isArray(agent.capabilities) ? agent.capabilities : []
          }
          if (idx >= 0) {
            this.items.splice(idx, 1, entry)
          } else {
            this.items.push(entry)
          }
          return entry
        }
        return null
      } catch (error) {
        this.createError = error instanceof Error ? error.message : String(error)
        return null
      } finally {
        this.creating = false
      }
    }
    ,
    async update(payload) {
      if (this.updating) return null
      this.updating = true
      this.updateError = null
      try {
        const agent = await api.updateAgent(payload)
        if (agent?.id) {
          const entry = {
            id: agent.id,
            name: agent.name ?? agent.id,
            description: agent.description ?? '',
            runtimeKind: agent.runtimeKind ?? useCapabilitiesStore().defaultRuntime,
            systemInstructions: agent.systemInstructions ?? '',
            temperature: typeof agent.temperature === 'number' ? agent.temperature : null,
            tools: Array.isArray(agent.tools) ? agent.tools : [],
            workflows: Array.isArray(agent.workflows) ? agent.workflows : [],
            capabilities: Array.isArray(agent.capabilities) ? agent.capabilities : []
          }
          const idx = this.items.findIndex((i) => i.id === agent.id)
          if (idx >= 0) this.items.splice(idx, 1, entry)
          else this.items.push(entry)
          return entry
        }
        return null
      } catch (err) {
        this.updateError = err instanceof Error ? err.message : String(err)
        return null
      } finally {
        this.updating = false
      }
    }
  }
})
