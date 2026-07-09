import { createApp } from 'vue'
import { createPinia } from 'pinia'
import { router } from './router.js'
import App from './App.vue'
import { initUiPreferences } from './utils/uiPreferences.js'
import '@fontsource/inter/400.css'
import '@fontsource/inter/600.css'
import './assets/app.css'

// Apply saved theme / content-size to <html> before mount to avoid a flash of the wrong theme.
initUiPreferences()

const app = createApp(App)
app.use(createPinia())
app.use(router)
app.mount('#app')
