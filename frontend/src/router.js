import { createRouter, createWebHistory } from 'vue-router'
import { getBasePath } from './services/runtime-config.js'
import { useCapabilitiesStore } from './stores/capabilities.store.js'

const PlaygroundView = () => import('./views/PlaygroundView.vue')
const WorkflowsView = () => import('./views/WorkflowsView.vue')
const AgentsView = () => import('./views/AgentsView.vue')
const ToolsView = () => import('./views/ToolsView.vue')
const SettingsView = () => import('./views/SettingsView.vue')

const routes = [
  { path: '/', redirect: '/playground' },
  { path: '/playground', component: PlaygroundView, meta: { title: 'playground', section: 'playground' } },
  { path: '/workflows', component: WorkflowsView, meta: { title: 'workflows', section: 'workflows' } },
  { path: '/agents', component: AgentsView, meta: { title: 'agents', section: 'agents' } },
  { path: '/tools', component: ToolsView, meta: { title: 'tools', section: 'tools' } },
  { path: '/settings', component: SettingsView, meta: { title: 'settings', section: 'settings' } }
]

export const router = createRouter({
  // Honor the <base href> injected when the SPA is embedded under a path prefix
  // so deep links resolve correctly.
  history: createWebHistory(getBasePath() + '/'),
  routes
})

// Redirect routes for backend-disabled sections to the playground.
router.beforeEach(async (to) => {
  const section = to.meta?.section
  if (!section || section === 'playground') {
    return true
  }
  const capabilities = useCapabilitiesStore()
  await capabilities.load()
  if (!capabilities.sectionEnabled(section)) {
    return '/playground'
  }
  return true
})
