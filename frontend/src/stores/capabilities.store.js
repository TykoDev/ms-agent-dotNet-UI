import { defineStore } from 'pinia'
import { api } from '../services/api.service.js'

// Everything-enabled fallback used when /api/capabilities is unavailable
// (older backends, network failure) so the full dev UI keeps working.
const defaultCaps = () => ({
  chat: true,
  agents: true,
  agentEditing: true,
  tools: true,
  workflows: true,
  executors: true,
  settings: true,
  runtimes: ['maf'],
  liveModelConfigured: true,
  framework: null
})

let loadPromise = null

export const useCapabilitiesStore = defineStore('capabilities', {
  state: () => ({
    caps: null,
    loading: false,
    error: null
  }),
  getters: {
    loaded: (state) => state.caps !== null,
    chatEnabled: (state) => state.caps?.chat ?? true,
    agentsEnabled: (state) => state.caps?.agents ?? true,
    agentEditingEnabled: (state) => state.caps?.agentEditing ?? true,
    toolsEnabled: (state) => state.caps?.tools ?? true,
    workflowsEnabled: (state) => state.caps?.workflows ?? true,
    executorsEnabled: (state) => state.caps?.executors ?? true,
    settingsEnabled: (state) => state.caps?.settings ?? true,
    // The settings page hosts both the environment summary and executor config.
    settingsVisible() {
      return this.settingsEnabled || this.executorsEnabled
    },
    runtimes: (state) => {
      const list = state.caps?.runtimes
      return Array.isArray(list) && list.length > 0 ? list : ['maf']
    },
    defaultRuntime() {
      return this.runtimes[0] ?? 'maf'
    },
    liveModelConfigured: (state) => state.caps?.liveModelConfigured ?? true,
    framework: (state) => state.caps?.framework ?? null,
    frameworkLabel() {
      const fw = this.framework
      if (!fw?.name) {
        return ''
      }
      return fw.version ? `${fw.name} ${fw.version}` : fw.name
    },
    /** Whether a UI section (nav id / route) is enabled. */
    sectionEnabled() {
      return (section) => {
        switch (section) {
          case 'playground':
            return true
          case 'agents':
            return this.agentsEnabled
          case 'tools':
            return this.toolsEnabled
          case 'workflows':
            return this.workflowsEnabled
          case 'settings':
            return this.settingsVisible
          default:
            return true
        }
      }
    }
  },
  actions: {
    async load() {
      if (this.caps) {
        return this.caps
      }
      if (loadPromise) {
        return loadPromise
      }
      loadPromise = (async () => {
        this.loading = true
        this.error = null
        try {
          const caps = await api.getCapabilities()
          this.caps = { ...defaultCaps(), ...(caps && typeof caps === 'object' ? caps : {}) }
        } catch (error) {
          // Fall back to everything-enabled so older backends keep working.
          this.error = error instanceof Error ? error.message : String(error)
          this.caps = defaultCaps()
        } finally {
          this.loading = false
          loadPromise = null
        }
        return this.caps
      })()
      return loadPromise
    }
  }
})
