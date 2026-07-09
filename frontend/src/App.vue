<script setup>
import { computed, nextTick, onMounted, watch } from 'vue'
import feather from 'feather-icons'
import { useRoute } from 'vue-router'
import logoUrl from '@/assets/logo.png'
import { theme, fontScale, toggleTheme, toggleFontScale } from '@/utils/uiPreferences.js'
import { useCapabilitiesStore } from '@/stores/capabilities.store.js'

const route = useRoute()
const capabilitiesStore = useCapabilitiesStore()

const allNavItems = [
  { id: 'workflows', icon: 'git-merge', to: '/workflows' },
  { id: 'playground', icon: 'play-circle', to: '/playground' },
  { id: 'agents', icon: 'users', to: '/agents' },
  { id: 'tools', icon: 'tool', to: '/tools' },
  { id: 'settings', icon: 'settings', to: '/settings' }
]

const navItems = computed(() => allNavItems.filter((item) => capabilitiesStore.sectionEnabled(item.id)))
const frameworkLabel = computed(() => capabilitiesStore.frameworkLabel)

const currentPageLabel = computed(() => route.meta.title ?? 'playground')

const refreshIcons = () => {
  nextTick(() => {
    try {
      feather.replace()
    } catch { /* icon rendering is best-effort; ignore failures */ }
  })
}

onMounted(() => {
  capabilitiesStore.load().finally(refreshIcons)
  refreshIcons()
})
watch(() => route.fullPath, refreshIcons)
watch(navItems, refreshIcons)
</script>

<template>
  <div class="flex h-screen w-full">
    <nav class="w-20 bg-slate-900 border-r border-slate-800 flex flex-col items-center py-4">
      <router-link to="/" class="mb-8 flex items-center justify-center" aria-label="Home">
        <img :src="logoUrl" alt="Logo" class="w-11 h-11 object-contain" />
      </router-link>
      <ul class="flex flex-col items-center space-y-2 w-full">
        <li v-for="item in navItems" :key="item.id" class="w-full">
          <router-link
            :to="item.to"
            class="w-full flex justify-center p-3 rounded-lg transition-colors duration-200"
            :class="route.path === item.to ? 'bg-blue-600 text-white' : 'text-slate-400 hover:bg-slate-800 hover:text-slate-200'"
          >
            <i :data-feather="item.icon" class="sidebar-icon"></i>
          </router-link>
        </li>
      </ul>
      <div
        v-if="frameworkLabel"
        class="mt-auto px-1 pb-1 pt-4 text-center text-[9px] leading-tight text-slate-600"
        :title="frameworkLabel"
      >
        {{ frameworkLabel }}
      </div>
    </nav>

    <main class="flex-1 flex flex-col">
      <header class="bg-slate-900 border-b border-slate-800 flex items-center justify-between h-[65px] px-6 flex-shrink-0">
        <h1 class="text-xl font-bold text-slate-200 capitalize">{{ currentPageLabel }}</h1>
        <div class="flex items-center gap-4">
          <button
            type="button"
            class="text-slate-400 hover:text-slate-100 transition-colors"
            :aria-label="theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'"
            :title="theme === 'dark' ? 'Dark theme (click for light)' : 'Light theme (click for dark)'"
            @click="toggleTheme"
          >
            <svg v-if="theme === 'dark'" xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"></path>
            </svg>
            <svg v-else xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <circle cx="12" cy="12" r="5"></circle>
              <line x1="12" y1="1" x2="12" y2="3"></line>
              <line x1="12" y1="21" x2="12" y2="23"></line>
              <line x1="4.22" y1="4.22" x2="5.64" y2="5.64"></line>
              <line x1="18.36" y1="18.36" x2="19.78" y2="19.78"></line>
              <line x1="1" y1="12" x2="3" y2="12"></line>
              <line x1="21" y1="12" x2="23" y2="12"></line>
              <line x1="4.22" y1="19.78" x2="5.64" y2="18.36"></line>
              <line x1="18.36" y1="5.64" x2="19.78" y2="4.22"></line>
            </svg>
          </button>
          <button
            type="button"
            class="text-slate-400 hover:text-slate-100 transition-colors flex items-center justify-center w-6 h-6 font-bold leading-none"
            :aria-label="fontScale === 'normal' ? 'Switch to smaller content size' : 'Switch to normal content size'"
            :title="fontScale === 'normal' ? 'Normal size (click for small)' : 'Small size (click for normal)'"
            @click="toggleFontScale"
          >
            <span v-if="fontScale === 'normal'" class="text-xl">A</span>
            <span v-else class="text-xs">a</span>
          </button>
          <a
            class="text-slate-400 hover:text-slate-100 transition-colors"
            href="https://github.com/microsoft/agent-framework"
            target="_blank"
            rel="noopener noreferrer"
            aria-label="Open documentation"
          >
            <i data-feather="help-circle"></i>
          </a>
        </div>
      </header>

      <div class="flex-1 overflow-y-auto p-6 main-content">
        <router-view />
      </div>
    </main>
  </div>
</template>

<style scoped>
.sidebar-icon {
  stroke-width: 1.5;
}
.main-content {
  background-color: var(--color-slate-950);
}
</style>
