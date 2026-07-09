import * as signalR from '@microsoft/signalr'
import { apiUrl, hubUrl } from './runtime-config.js'

class ApiService {
  constructor() {
    this.connection = null
    this.joinedConversationId = null
    this.handlers = {}
  }

  async ensureConnection() {
    if (!this.connection) {
      this.connection = new signalR.HubConnectionBuilder()
        .withUrl(hubUrl())
        .withAutomaticReconnect()
        .build()
    }

    if (this.connection.state === signalR.HubConnectionState.Disconnected) {
      try {
        await this.connection.start()
      } catch (error) {
        this.handlers.onStatusChange?.('error', error)
        throw error
      }
    }
  }

  async connect(conversationId, handlers = {}) {
    this.handlers = handlers
    handlers.onStatusChange?.('connecting')

    await this.ensureConnection()

    this.bindConnectionLifecycle()

    if (this.joinedConversationId && this.joinedConversationId !== conversationId) {
      await this.connection.invoke('LeaveConversation', this.joinedConversationId)
    }

    if (conversationId && this.joinedConversationId !== conversationId) {
      await this.connection.invoke('JoinConversation', conversationId)
      this.joinedConversationId = conversationId
    }

    if (handlers.onMessage) {
      this.connection.off('ReceiveMessageUpdate')
      this.connection.on('ReceiveMessageUpdate', handlers.onMessage)
    }

    handlers.onStatusChange?.('connected')
  }

  bindConnectionLifecycle() {
    if (!this.connection) return

    this.connection.onclose = (error) => {
      this.handlers.onStatusChange?.('disconnected', error)
    }
    this.connection.onreconnecting = (error) => {
      this.handlers.onStatusChange?.('reconnecting', error)
    }
    this.connection.onreconnected = () => {
      this.handlers.onStatusChange?.('connected')
      if (this.joinedConversationId) {
        // Rejoin group after reconnect if needed
        this.connection?.invoke('JoinConversation', this.joinedConversationId).catch(() => {})
      }
    }
  }

  async getCapabilities() {
    const res = await fetch(apiUrl('/api/capabilities'))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to load capabilities')
    }
    return res.json()
  }

  async startChat(agentId, conversationId, userMessage) {
    const res = await fetch(apiUrl(`/api/chat/${encodeURIComponent(agentId)}`), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ conversationId, userMessage })
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to start chat')
    }
    return res.json()
  }

  async stopChat(conversationId) {
    const res = await fetch(apiUrl(`/api/chat/${encodeURIComponent(conversationId)}/stop`), {
      method: 'POST'
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to stop chat')
    }
    return res.json()
  }

  async getTools(category) {
    const query = category ? `?category=${encodeURIComponent(category)}` : ''
    const res = await fetch(apiUrl(`/api/tools${query}`))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to load tool catalog')
    }
    return res.json()
  }

  async updateTool(payload) {
    const res = await fetch(apiUrl('/api/tools'), {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to update tool')
    }
    return res.json()
  }
  
  async registerTool(payload) {
    const res = await fetch(apiUrl('/api/tools'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to register tool')
    }
    return res.json()
  }

  async getAgents() {
    const res = await fetch(apiUrl('/api/agents'))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to load agents')
    }
    return res.json()
  }

  async createAgent(payload) {
    const res = await fetch(apiUrl('/api/agents'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to create agent')
    }
    return res.json()
  }

  async updateAgent(payload) {
    // Using POST upsert as permitted
    const res = await fetch(apiUrl('/api/agents'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to update agent')
    }
    return res.json()
  }

  async getWorkflows() {
    const res = await fetch(apiUrl('/api/workflows'))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to load workflows')
    }
    return res.json()
  }

  async getWorkflowPreview(id) {
    const res = await fetch(apiUrl(`/api/workflows/${encodeURIComponent(id)}/visualize`))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || `Failed to load workflow ${id}`)
    }
    return res.json()
  }

  async createWorkflow(payload) {
    const res = await fetch(apiUrl('/api/workflows'), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to create workflow')
    }
    return res.json()
  }

  async getEnvironmentSummary() {
    const res = await fetch(apiUrl('/api/settings'))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to load environment summary')
    }
    return res.json()
  }

  async getExecutors() {
    const res = await fetch(apiUrl('/api/executors'))
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to load executors')
    }
    return res.json()
  }

  async updateExecutor(payload) {
    const res = await fetch(apiUrl('/api/executors'), {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    })
    if (!res.ok) {
      const text = await res.text()
      throw new Error(text || 'Failed to update executor')
    }
  }
}

export const api = new ApiService()
