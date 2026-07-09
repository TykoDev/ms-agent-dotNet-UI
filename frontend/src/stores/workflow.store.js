import { defineStore } from 'pinia'
import { api } from '../services/api.service.js'

export const useWorkflowStore = defineStore('workflows', {
  state: () => ({
    templates: [],
    loading: false,
    catalogError: null,
    previewError: null,
    previewDiagram: null,
    previewDiagramType: null,
    previewDefinition: null,
    previewDefinitionType: null,
    previewTags: [],
    previewId: null,
    previewLoading: false
  }),
  getters: {
    categories: (state) => {
      const map = new Map()
      for (const template of state.templates) {
        const key = template.category ?? 'templates'
        if (!map.has(key)) {
          map.set(key, [])
        }
        map.get(key).push(template)
      }
      return Array.from(map.entries()).map(([key, items]) => ({
        key,
        items: items.slice().sort((a, b) => a.name.localeCompare(b.name))
      }))
    }
  },
  actions: {
    async loadTemplates(force = false) {
      if (this.loading) {
        return
      }
      if (!force && this.templates.length > 0) {
        return
      }
      this.loading = true
      this.catalogError = null
      try {
        const response = await api.getWorkflows()
        const items = Array.isArray(response?.templates) ? response.templates : []
        this.templates = items.map((item) => ({
          id: item?.id,
          name: item?.name ?? item?.id ?? 'Workflow',
          description: item?.description ?? '',
          category: item?.category ?? 'templates',
          sourcePath: item?.sourcePath ?? '',
          sourceType: item?.sourceType ?? 'yaml',
          diagramPath: item?.diagramPath ?? '',
          diagramType: item?.diagramType ?? 'mermaid',
          tags: Array.isArray(item?.tags) ? item.tags : []
        }))
      } catch (error) {
        this.catalogError = error instanceof Error ? error.message : String(error)
      } finally {
        this.loading = false
      }
    },
    async loadPreview(id) {
      if (!id) {
        this.previewDiagram = null
        this.previewDiagramType = null
        this.previewDefinition = null
        this.previewDefinitionType = null
        this.previewTags = []
        this.previewId = null
        this.previewError = null
        return
      }
      this.previewId = id
      this.previewLoading = true
      this.previewError = null
      try {
        const response = await api.getWorkflowPreview(id)
        this.previewDiagram = response?.diagram ?? null
        this.previewDiagramType = response?.diagramType ?? null
        this.previewDefinition = response?.definition ?? null
        this.previewDefinitionType = response?.definitionType ?? null
        this.previewTags = Array.isArray(response?.tags) ? response.tags : []
      } catch (error) {
        this.previewDiagram = null
        this.previewDiagramType = null
        this.previewDefinition = null
        this.previewDefinitionType = null
        this.previewTags = []
        this.previewError = error instanceof Error ? error.message : String(error)
      } finally {
        this.previewLoading = false
      }
    },
    async createWorkflow(payload) {
      if (!payload?.id) {
        throw new Error('Workflow id is required')
      }
      const result = await api.createWorkflow(payload)
      const template = {
        id: result?.id ?? payload.id,
        name: result?.name ?? payload.name ?? payload.id,
        description: result?.description ?? payload.description ?? '',
        category: result?.category ?? payload.category ?? 'custom',
        sourcePath: result?.sourcePath ?? '',
        sourceType: result?.sourceType ?? payload.definitionType ?? 'yaml',
        diagramPath: result?.diagramPath ?? '',
        diagramType: result?.diagramType ?? payload.diagramType ?? 'mermaid',
        tags: Array.isArray(result?.tags) ? result.tags : Array.isArray(payload?.tags) ? payload.tags : []
      }

      const index = this.templates.findIndex((item) => item.id === template.id)
      if (index >= 0) {
        this.templates.splice(index, 1, template)
      } else {
        this.templates.push(template)
      }

      return template
    }
  }
})
