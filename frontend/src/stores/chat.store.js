import { defineStore } from 'pinia'
import { api } from '../services/api.service.js'

const timestamp = () => new Date().toISOString()
const hrtime = () => (typeof performance !== 'undefined' && performance?.now ? performance.now() : Date.now())
const newId = () => {
  if (typeof globalThis !== 'undefined' && globalThis.crypto?.randomUUID) {
    return globalThis.crypto.randomUUID()
  }
  return `${Date.now()}-${Math.random().toString(36).slice(2, 10)}`
}

export const useChatStore = defineStore('chat', {
  state: () => ({
    agentId: null,
    conversationId: newId(),
    userMessage: '',
    history: [],
    connectionState: 'disconnected',
    isStreaming: false,
    error: null,
    logs: [],
    agents: [],
    operation: {
      id: null,
      startedAt: 0,
      inputLength: 0,
      outputChars: 0
    }
  }),
  getters: {
    hasMessages: (state) => state.history.length > 0,
    agentOptions: (state) => state.agents.map((item) => ({
      value: item.id,
      label: item.name
    })),
    activeAgent: (state) => state.agents.find((item) => item.id === state.agentId) ?? null
  },
  actions: {
    addLog(level, message, detail) {
      this.logs.unshift({
        id: newId(),
        level,
        message,
        detail,
        timestamp: timestamp()
      })
      if (this.logs.length > 200) {
        this.logs.pop()
      }
    },
    async ensureConnected() {
      await api.connect(this.conversationId, {
        onMessage: (delta) => this.handleDelta(delta),
        onStatusChange: (state, error) => this.handleStatusChange(state, error)
      })
    },
    handleStatusChange(state, error) {
      this.connectionState = state
      if (error) {
        const message = error instanceof Error ? error.message : String(error)
        this.addLog('error', 'Connection issue', message)
        this.error = message
      } else if (state === 'connected') {
        this.error = null
      }
    },
    handleDelta(delta) {
      const type = delta?.type ?? delta?.Type ?? ''
      const normalised = type.toLowerCase()

      switch (normalised) {
        case 'started':
          this.isStreaming = true
          this.addLog('info', 'agent.run_streaming', JSON.stringify({
            agentId: this.agentId,
            requestId: this.operation.id,
            event: 'started'
          }))
          this.history.push({
            id: newId(),
            role: 'assistant',
            text: '',
            streaming: true,
            timestamp: timestamp()
          })
          break
        case 'text': {
          const content = delta?.content ?? delta?.Content ?? ''
          if (!content) return
          this.operation.outputChars += content.length
          // Append to the trailing assistant bubble; if the last entry is a tool
          // chip (or user message), start a new segment so text after a tool call
          // renders below the chip.
          const last = this.history[this.history.length - 1]
          if (last && last.role === 'assistant') {
            last.text += content
          } else {
            this.history.push({
              id: newId(),
              role: 'assistant',
              text: content,
              streaming: true,
              timestamp: timestamp()
            })
          }
          break
        }
        case 'toolcall': {
          const raw = delta?.content ?? delta?.Content ?? ''
          this.addLog('debug', 'agent.tool_call', typeof raw === 'string' ? raw : JSON.stringify(raw))
          let parsed = null
          try {
            parsed = typeof raw === 'string' ? JSON.parse(raw) : raw
          } catch { /* not JSON; fall through to plain debug handling */ }
          if (!parsed || typeof parsed !== 'object') {
            // Unparseable payload: keep it visible as a plain debug line only.
            break
          }
          // Drop a trailing empty assistant bubble (created by 'started') so the
          // tool chip does not leave an empty message behind.
          const last = this.history[this.history.length - 1]
          if (last && last.role === 'assistant' && last.streaming && !last.text) {
            this.history.pop()
          }
          this.history.push({
            id: newId(),
            role: 'tool',
            callId: parsed.callId ?? null,
            name: parsed.name ?? 'unknown',
            arguments: parsed.arguments ?? null,
            result: null,
            status: 'running',
            expanded: false,
            timestamp: timestamp()
          })
          break
        }
        case 'toolresult': {
          const raw = delta?.content ?? delta?.Content ?? ''
          this.addLog('debug', 'agent.tool_result', typeof raw === 'string' ? raw : JSON.stringify(raw))
          let parsed = null
          try {
            parsed = typeof raw === 'string' ? JSON.parse(raw) : raw
          } catch { /* not JSON; fall through to plain debug handling */ }
          if (!parsed || typeof parsed !== 'object') {
            break
          }
          const entry = [...this.history].reverse().find((item) =>
            item.role === 'tool' &&
            (parsed.callId != null ? item.callId === parsed.callId : item.status === 'running'))
          if (entry) {
            entry.result = parsed.result ?? null
            entry.status = 'done'
          } else {
            // Result without a matching call: surface it as its own chip.
            this.history.push({
              id: newId(),
              role: 'tool',
              callId: parsed.callId ?? null,
              name: 'unknown',
              arguments: null,
              result: parsed.result ?? null,
              status: 'done',
              expanded: false,
              timestamp: timestamp()
            })
          }
          break
        }
        case 'completed': {
          const lastAssistant = [...this.history].reverse().find((item) => item.role === 'assistant')
          if (lastAssistant) {
            lastAssistant.streaming = false
          }
          this.isStreaming = false
          const duration = this.operation.startedAt ? Math.round(hrtime() - this.operation.startedAt) : null
          this.addLog('info', 'agent.run completed', JSON.stringify({
            agentId: this.agentId,
            requestId: this.operation.id,
            durationMs: duration,
            inputLength: this.operation.inputLength,
            outputLength: this.operation.outputChars
          }))
          this.resetOperation()
          break
        }
        case 'error': {
          const content = delta?.content ?? 'Agent reported an error.'
          let parsed = null
          try {
            parsed = typeof content === 'string' && content.trim().startsWith('{') ? JSON.parse(content) : null
          } catch { /* content is not valid JSON; leave parsed as null */ }
          this.error = content
          this.isStreaming = false
          this.addLog('error', 'agent.run error', JSON.stringify({
            agentId: this.agentId,
            requestId: this.operation.id,
            detail: content,
            parsed
          }))
          this.resetOperation()
          break
        }
        default:
          this.addLog('debug', 'Received delta', JSON.stringify(delta))
      }
    },
    ensureOperationId() {
      if (this.operation.id) {
        return this.operation.id
      }
      const id = newId()
      this.operation.id = id
      return id
    },
    resetOperation() {
      this.operation.id = null
      this.operation.startedAt = 0
      this.operation.inputLength = 0
      this.operation.outputChars = 0
    },
    async send() {
      const trimmed = this.userMessage.trim()
      if (!trimmed) {
        return
      }

      if (!this.agentId) {
        const detail = 'Select an agent before sending a message.'
        this.error = detail
        this.addLog('warn', 'No agent selected', detail)
        return
      }

      this.history.push({
        id: newId(),
        role: 'user',
        text: trimmed,
        timestamp: timestamp()
      })
      this.addLog('info', 'agent.run started', JSON.stringify({
        agentId: this.agentId,
        conversationId: this.conversationId,
        inputLength: trimmed.length,
        requestId: this.ensureOperationId()
      }))
      this.operation.inputLength = trimmed.length
      this.operation.outputChars = 0
  this.operation.startedAt = hrtime()
      this.userMessage = ''
      this.error = null

      try {
        await this.ensureConnected()
  await api.startChat(this.agentId, this.conversationId, trimmed)
      } catch (error) {
        const message = error instanceof Error ? error.message : 'Failed to start chat.'
        this.error = message
        this.isStreaming = false
        this.addLog('error', 'Failed to invoke agent', message)
        this.resetOperation()
      }
    },
    resetConversation() {
  this.conversationId = newId()
      this.history = []
      this.isStreaming = false
      this.error = null
      this.addLog('info', 'Conversation reset.')
      this.ensureConnected().catch((error) => {
        const message = error instanceof Error ? error.message : String(error)
        this.error = message
        this.addLog('error', 'Failed to reconnect', message)
      })
    },
    clearLogs() {
      this.logs = []
    },
    async loadAgents() {
      try {
        const response = await api.getAgents()
        const rawItems = Array.isArray(response) ? response : []
        const agents = rawItems.map((item) => ({
          id: item?.id,
          name: item?.name ?? item?.id ?? 'Agent',
          description: item?.description ?? '',
          runtimeKind: item?.runtimeKind ?? 'stub'
        }))

        this.agents = agents

        if (agents.length === 0) {
          this.addLog('warn', 'No agents discovered from agent registry.')
          return
        }

        if (!this.agentId || !agents.some((item) => item.id === this.agentId)) {
          const first = agents[0]
          this.agentId = first.id
          this.addLog('info', `Default agent set to ${first.name}.`)
        }
      } catch (error) {
        const message = error instanceof Error ? error.message : String(error)
        this.addLog('error', 'Failed to load agents', message)
      }
    },
    switchAgent(agentId) {
      if (!agentId || this.agentId === agentId) {
        return
      }

      const nextAgent = this.agents.find((item) => item.id === agentId)
      if (!nextAgent) {
        this.addLog('warn', 'Attempted to switch to unknown agent.', agentId)
        return
      }

      this.agentId = agentId
      this.addLog('info', `Switched agent to ${nextAgent.name}.`)
      this.resetConversation()
    }
  }
})
