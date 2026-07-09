const FLOW_DIRECTIONS = new Set(['TD', 'TB', 'BT', 'LR', 'RL'])

const NODE_STYLES = {
  process: { fill: '#f8fafc', stroke: '#2563eb' },
  decision: { fill: '#fff7ed', stroke: '#f97316' },
  terminal: { fill: '#ecfdf5', stroke: '#10b981' },
  database: { fill: '#f0f9ff', stroke: '#0284c7' },
  subroutine: { fill: '#f8fafc', stroke: '#7c3aed' }
}

const stripComments = (line) => line.trim().replace(/;$/, '')

const escapeSvg = (value) => String(value ?? '')
  .replace(/&/g, '&amp;')
  .replace(/</g, '&lt;')
  .replace(/>/g, '&gt;')
  .replace(/"/g, '&quot;')
  .replace(/'/g, '&#39;')

const decodeLabel = (value) => String(value ?? '')
  .trim()
  .replace(/^['"]|['"]$/g, '')

const normalizeLines = (source) => String(source ?? '')
  .split(/\r?\n/)
  .map(stripComments)
  .filter((line) => line && !line.startsWith('%%'))

const splitLongWord = (word, limit) => {
  const chunks = []
  for (let index = 0; index < word.length; index += limit) {
    chunks.push(word.slice(index, index + limit))
  }
  return chunks
}

const wrapLabel = (label, limit = 20) => {
  const words = String(label ?? '').trim().split(/\s+/).filter(Boolean)
  if (words.length === 0) return ['']

  const lines = []
  let current = ''
  for (const word of words) {
    if (word.length > limit) {
      if (current) {
        lines.push(current)
        current = ''
      }
      lines.push(...splitLongWord(word, limit))
      continue
    }

    const next = current ? `${current} ${word}` : word
    if (next.length > limit && current) {
      lines.push(current)
      current = word
    } else {
      current = next
    }
  }

  if (current) lines.push(current)
  return lines
}

const createText = (lines, x, y, className = 'workflow-diagram__text') => {
  const lineHeight = 15
  const startY = y - ((lines.length - 1) * lineHeight) / 2
  const tspans = lines.map((line, index) => (
    `<tspan x="${x}" y="${startY + index * lineHeight}">${escapeSvg(line)}</tspan>`
  )).join('')

  return `<text class="${className}" text-anchor="middle" dominant-baseline="middle">${tspans}</text>`
}

const parseNodeExpression = (expression) => {
  const source = String(expression ?? '').trim()
  const patterns = [
    { regex: /^([A-Za-z0-9_.$-]+)\s*\(\((.+)\)\)$/, kind: 'terminal' },
    { regex: /^([A-Za-z0-9_.$-]+)\s*\[\[(.+)\]\]$/, kind: 'subroutine' },
    { regex: /^([A-Za-z0-9_.$-]+)\s*\[\((.+)\)\]$/, kind: 'database' },
    { regex: /^([A-Za-z0-9_.$-]+)\s*\{(.+)\}$/, kind: 'decision' },
    { regex: /^([A-Za-z0-9_.$-]+)\s*\[(.+)\]$/, kind: 'process' }
  ]

  for (const { regex, kind } of patterns) {
    const match = source.match(regex)
    if (match) {
      return { id: match[1], label: decodeLabel(match[2]), kind }
    }
  }

  return { id: source, label: source, kind: 'process' }
}

const parseFlowEdge = (line) => {
  const pipeLabel = line.match(/^(.*?)\s*-->\s*\|([^|]+)\|\s*(.*?)$/)
  if (pipeLabel) {
    return {
      from: pipeLabel[1],
      to: pipeLabel[3],
      label: decodeLabel(pipeLabel[2])
    }
  }

  const dashLabel = line.match(/^(.*?)\s*--\s*(.*?)\s*-->\s*(.*?)$/)
  if (dashLabel) {
    return {
      from: dashLabel[1],
      to: dashLabel[3],
      label: decodeLabel(dashLabel[2])
    }
  }

  const plain = line.match(/^(.*?)\s*-->\s*(.*?)$/)
  if (plain) {
    return {
      from: plain[1],
      to: plain[2],
      label: ''
    }
  }

  return null
}

const addFlowNode = (nodes, expression) => {
  const parsed = parseNodeExpression(expression)
  if (!parsed.id) return null

  const existing = nodes.get(parsed.id)
  if (!existing) {
    nodes.set(parsed.id, parsed)
    return parsed
  }

  if (existing.label === existing.id && parsed.label !== parsed.id) {
    existing.label = parsed.label
  }
  if (existing.kind === 'process' && parsed.kind !== 'process') {
    existing.kind = parsed.kind
  }
  return existing
}

const parseFlowchart = (lines) => {
  const nodes = new Map()
  const edges = []

  for (const line of lines) {
    const edge = parseFlowEdge(line)
    if (!edge) {
      addFlowNode(nodes, line)
      continue
    }

    const from = addFlowNode(nodes, edge.from)
    const to = addFlowNode(nodes, edge.to)
    if (from && to) {
      edges.push({ from: from.id, to: to.id, label: edge.label })
    }
  }

  return { nodes, edges }
}

const rankFlowNodes = (nodes, edges) => {
  const outgoing = new Map([...nodes.keys()].map((id) => [id, []]))
  const incoming = new Map([...nodes.keys()].map((id) => [id, 0]))

  for (const edge of edges) {
    outgoing.get(edge.from)?.push(edge)
    incoming.set(edge.to, (incoming.get(edge.to) ?? 0) + 1)
  }

  const roots = [...nodes.keys()].filter((id) => (incoming.get(id) ?? 0) === 0)
  if (roots.length === 0 && nodes.size > 0) roots.push([...nodes.keys()][0])

  const ranks = new Map([...nodes.keys()].map((id) => [id, 0]))
  const visit = (id, rank, path) => {
    ranks.set(id, Math.max(ranks.get(id) ?? 0, rank))
    for (const edge of outgoing.get(id) ?? []) {
      if (path.has(edge.to)) {
        edge.back = true
        continue
      }
      const nextRank = rank + 1
      if (nextRank >= (ranks.get(edge.to) ?? 0)) {
        visit(edge.to, nextRank, new Set([...path, edge.to]))
      }
    }
  }

  for (const root of roots) {
    visit(root, 0, new Set([root]))
  }

  return ranks
}

const buildFlowLayout = (nodes, edges, direction) => {
  const ranks = rankFlowNodes(nodes, edges)
  const groups = new Map()

  for (const node of nodes.values()) {
    const rank = ranks.get(node.id) ?? 0
    if (!groups.has(rank)) groups.set(rank, [])
    groups.get(rank).push(node)
  }

  for (const group of groups.values()) {
    group.sort((a, b) => a.id.localeCompare(b.id))
  }

  const horizontal = direction === 'LR' || direction === 'RL'
  const rankGap = horizontal ? 210 : 145
  const rowGap = horizontal ? 94 : 112
  const margin = 56

  for (const node of nodes.values()) {
    const textLines = wrapLabel(node.label)
    const maxLine = Math.max(...textLines.map((line) => line.length), 4)
    node.lines = textLines
    node.width = Math.max(92, Math.min(228, maxLine * 7.2 + 36))
    node.height = Math.max(48, textLines.length * 16 + 28)
  }

  const rankNumbers = [...groups.keys()].sort((a, b) => a - b)
  const widestGroup = Math.max(...[...groups.values()].map((group) => group.length), 1)
  const width = horizontal
    ? margin * 2 + Math.max(rankNumbers.length - 1, 0) * rankGap + 240
    : margin * 2 + Math.max(widestGroup - 1, 0) * rowGap + 240
  const height = horizontal
    ? margin * 2 + Math.max(widestGroup - 1, 0) * rowGap + 120
    : margin * 2 + Math.max(rankNumbers.length - 1, 0) * rankGap + 120

  for (const [rank, group] of groups) {
    const groupSpan = (group.length - 1) * rowGap
    group.forEach((node, index) => {
      if (horizontal) {
        node.x = margin + rank * rankGap + 100
        node.y = height / 2 - groupSpan / 2 + index * rowGap
      } else {
        node.x = width / 2 - groupSpan / 2 + index * rowGap
        node.y = margin + rank * rankGap + 60
      }
    })
  }

  return { width, height, horizontal }
}

const renderFlowNode = (node) => {
  const style = NODE_STYLES[node.kind] ?? NODE_STYLES.process
  const x = node.x - node.width / 2
  const y = node.y - node.height / 2
  const text = createText(node.lines, node.x, node.y)

  if (node.kind === 'decision') {
    const points = [
      `${node.x},${y}`,
      `${x + node.width},${node.y}`,
      `${node.x},${y + node.height}`,
      `${x},${node.y}`
    ].join(' ')
    return `<g><polygon class="workflow-diagram__node" points="${points}" fill="${style.fill}" stroke="${style.stroke}" />${text}</g>`
  }

  if (node.kind === 'terminal') {
    return `<g><ellipse class="workflow-diagram__node" cx="${node.x}" cy="${node.y}" rx="${node.width / 2}" ry="${node.height / 2}" fill="${style.fill}" stroke="${style.stroke}" />${text}</g>`
  }

  if (node.kind === 'database') {
    const top = y + 8
    const bottom = y + node.height - 8
    return `<g><path class="workflow-diagram__node" d="M${x},${top} C${x},${y - 2} ${x + node.width},${y - 2} ${x + node.width},${top} L${x + node.width},${bottom} C${x + node.width},${bottom + 10} ${x},${bottom + 10} ${x},${bottom} Z" fill="${style.fill}" stroke="${style.stroke}" /><path d="M${x},${top} C${x},${top + 18} ${x + node.width},${top + 18} ${x + node.width},${top}" fill="none" stroke="${style.stroke}" stroke-width="1.4" />${text}</g>`
  }

  const extra = node.kind === 'subroutine'
    ? `<rect x="${x + 7}" y="${y + 7}" width="${node.width - 14}" height="${node.height - 14}" rx="6" fill="none" stroke="${style.stroke}" stroke-width="1.2" />`
    : ''
  return `<g><rect class="workflow-diagram__node" x="${x}" y="${y}" width="${node.width}" height="${node.height}" rx="8" fill="${style.fill}" stroke="${style.stroke}" />${extra}${text}</g>`
}

const renderFlowEdge = (edge, nodes, horizontal) => {
  const from = nodes.get(edge.from)
  const to = nodes.get(edge.to)
  if (!from || !to) return ''

  let x1
  let y1
  let x2
  let y2
  let path

  if (horizontal) {
    x1 = from.x + from.width / 2
    y1 = from.y
    x2 = to.x - to.width / 2
    y2 = to.y
    if (edge.back || x2 <= x1) {
      const offset = Math.max(from.height, to.height) / 2 + 34
      path = `M${x1},${y1} C${x1 + 44},${y1 + offset} ${x2 - 44},${y2 + offset} ${x2},${y2}`
    } else {
      const mid = x1 + (x2 - x1) / 2
      path = `M${x1},${y1} C${mid},${y1} ${mid},${y2} ${x2},${y2}`
    }
  } else {
    x1 = from.x
    y1 = from.y + from.height / 2
    x2 = to.x
    y2 = to.y - to.height / 2
    if (edge.back || y2 <= y1) {
      const offset = Math.max(from.width, to.width) / 2 + 42
      path = `M${x1},${y1} C${x1 + offset},${y1 + 34} ${x2 + offset},${y2 - 34} ${x2},${y2}`
    } else {
      const mid = y1 + (y2 - y1) / 2
      path = `M${x1},${y1} C${x1},${mid} ${x2},${mid} ${x2},${y2}`
    }
  }

  const label = edge.label
    ? `<text class="workflow-diagram__edge-label" x="${(x1 + x2) / 2}" y="${(y1 + y2) / 2 - 6}" text-anchor="middle">${escapeSvg(edge.label)}</text>`
    : ''

  return `<g><path class="workflow-diagram__edge" d="${path}" marker-end="url(#workflow-arrow)" />${label}</g>`
}

const renderFlowchart = (direction, lines) => {
  const { nodes, edges } = parseFlowchart(lines)
  if (nodes.size === 0) throw new Error('No workflow nodes found in the diagram.')

  const layout = buildFlowLayout(nodes, edges, direction)
  const edgeSvg = edges.map((edge) => renderFlowEdge(edge, nodes, layout.horizontal)).join('')
  const nodeSvg = [...nodes.values()].map(renderFlowNode).join('')

  return createSvg(layout.width, layout.height, edgeSvg + nodeSvg)
}

const parseSequence = (lines) => {
  const participants = new Map()
  const messages = []

  const ensureParticipant = (id, label = id) => {
    if (!participants.has(id)) participants.set(id, { id, label })
    return participants.get(id)
  }

  for (const line of lines) {
    const participant = line.match(/^participant\s+(.+?)(?:\s+as\s+(.+))?$/i)
    if (participant) {
      ensureParticipant(participant[1].trim(), decodeLabel(participant[2] ?? participant[1]))
      continue
    }

    const message = line.match(/^(.+?)\s*(-->>|->>|-->|->)\s*(.+?)\s*:\s*(.+)$/)
    if (message) {
      const from = message[1].trim()
      const to = message[3].trim()
      ensureParticipant(from)
      ensureParticipant(to)
      messages.push({ from, to, arrow: message[2], label: decodeLabel(message[4]) })
    }
  }

  return { participants: [...participants.values()], messages }
}

const renderSequence = (lines) => {
  const { participants, messages } = parseSequence(lines)
  if (participants.length === 0) throw new Error('No sequence participants found in the diagram.')

  const margin = 48
  const spacing = 185
  const headerY = 34
  const firstMessageY = 122
  const messageGap = 58
  const width = margin * 2 + Math.max(participants.length - 1, 0) * spacing + 160
  const height = firstMessageY + Math.max(messages.length - 1, 0) * messageGap + 92
  const positions = new Map()

  participants.forEach((participant, index) => {
    positions.set(participant.id, {
      x: margin + 80 + index * spacing,
      label: participant.label,
      boxWidth: Math.max(104, Math.min(172, participant.label.length * 7.2 + 32))
    })
  })

  const participantSvg = participants.map((participant) => {
    const position = positions.get(participant.id)
    const x = position.x - position.boxWidth / 2
    const label = escapeSvg(position.label)
    return `<g><rect class="workflow-diagram__participant" x="${x}" y="${headerY}" width="${position.boxWidth}" height="40" rx="8" /><text class="workflow-diagram__text" x="${position.x}" y="${headerY + 20}" text-anchor="middle" dominant-baseline="middle">${label}</text><line class="workflow-diagram__lifeline" x1="${position.x}" y1="${headerY + 40}" x2="${position.x}" y2="${height - 32}" /></g>`
  }).join('')

  const messageSvg = messages.map((message, index) => {
    const from = positions.get(message.from)
    const to = positions.get(message.to)
    if (!from || !to) return ''

    const y = firstMessageY + index * messageGap
    const x1 = from.x
    const x2 = to.x
    const textX = (x1 + x2) / 2
    const dashed = message.arrow.startsWith('--') ? ' workflow-diagram__message--dashed' : ''
    const marker = x2 >= x1 ? 'workflow-arrow' : 'workflow-arrow-reverse'
    const labelLines = wrapLabel(message.label, 28)
    const label = createText(labelLines, textX, y - 17, 'workflow-diagram__message-label')

    return `<g><line class="workflow-diagram__message${dashed}" x1="${x1}" y1="${y}" x2="${x2}" y2="${y}" marker-end="url(#${marker})" />${label}</g>`
  }).join('')

  return createSvg(width, height, participantSvg + messageSvg)
}

const createSvg = (width, height, contents) => `
<svg class="workflow-diagram" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${width} ${height}" role="img" aria-label="Workflow diagram">
  <defs>
    <marker id="workflow-arrow" markerWidth="10" markerHeight="10" refX="9" refY="5" orient="auto" markerUnits="strokeWidth">
      <path d="M 0 0 L 10 5 L 0 10 z" fill="#64748b" />
    </marker>
    <marker id="workflow-arrow-reverse" markerWidth="10" markerHeight="10" refX="1" refY="5" orient="auto" markerUnits="strokeWidth">
      <path d="M 10 0 L 0 5 L 10 10 z" fill="#64748b" />
    </marker>
    <style>
      .workflow-diagram { width: 100%; height: auto; min-width: 640px; font-family: Inter, ui-sans-serif, system-ui, sans-serif; }
      .workflow-diagram__node, .workflow-diagram__participant { stroke-width: 2; filter: drop-shadow(0 8px 16px rgba(15, 23, 42, 0.12)); }
      .workflow-diagram__participant { fill: #f8fafc; stroke: #475569; }
      .workflow-diagram__edge, .workflow-diagram__message { fill: none; stroke: #64748b; stroke-width: 2; }
      .workflow-diagram__message--dashed { stroke-dasharray: 7 5; }
      .workflow-diagram__lifeline { stroke: #cbd5e1; stroke-width: 1.5; stroke-dasharray: 6 6; }
      .workflow-diagram__text { fill: #0f172a; font-size: 12px; font-weight: 700; }
      .workflow-diagram__edge-label, .workflow-diagram__message-label { fill: #334155; font-size: 11px; font-weight: 700; paint-order: stroke; stroke: #ffffff; stroke-width: 5px; stroke-linejoin: round; }
    </style>
  </defs>
  ${contents}
</svg>`

export const renderWorkflowDiagram = (source) => {
  const lines = normalizeLines(source)
  if (lines.length === 0) throw new Error('Provide a Mermaid workflow diagram to render.')

  const header = lines[0]
  if (/^sequenceDiagram\b/i.test(header)) {
    return renderSequence(lines.slice(1))
  }

  const flowHeader = header.match(/^(?:graph|flowchart)\s+([A-Za-z]+)\b/i)
  if (flowHeader) {
    const direction = flowHeader[1].toUpperCase()
    return renderFlowchart(FLOW_DIRECTIONS.has(direction) ? direction : 'TD', lines.slice(1))
  }

  throw new Error('Unsupported Mermaid diagram. Supported workflow diagrams: graph, flowchart, sequenceDiagram.')
}
