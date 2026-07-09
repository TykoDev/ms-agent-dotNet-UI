import { ref } from 'vue'

// Persisted UI preferences: color theme (dark/light) and content size (normal/small).
// Applied to <html> via data-attributes so a single CSS selector flips the whole app.

const THEME_KEY = 'ui.theme'
const FONT_KEY = 'ui.fontScale'

const theme = ref('dark') // 'dark' | 'light'
const fontScale = ref('normal') // 'normal' | 'small'

function applyTheme(value) {
  document.documentElement.dataset.theme = value
}

function applyFontScale(value) {
  document.documentElement.dataset.font = value
}

// Read saved preferences and apply them. Call before mounting the app to avoid a flash.
function initUiPreferences() {
  try {
    const savedTheme = localStorage.getItem(THEME_KEY)
    if (savedTheme === 'light' || savedTheme === 'dark') theme.value = savedTheme
    const savedFont = localStorage.getItem(FONT_KEY)
    if (savedFont === 'small' || savedFont === 'normal') fontScale.value = savedFont
  } catch { /* localStorage may be unavailable; fall back to defaults */ }
  applyTheme(theme.value)
  applyFontScale(fontScale.value)
}

function toggleTheme() {
  theme.value = theme.value === 'dark' ? 'light' : 'dark'
  applyTheme(theme.value)
  try { localStorage.setItem(THEME_KEY, theme.value) } catch { /* ignore persistence failure */ }
}

function toggleFontScale() {
  fontScale.value = fontScale.value === 'normal' ? 'small' : 'normal'
  applyFontScale(fontScale.value)
  try { localStorage.setItem(FONT_KEY, fontScale.value) } catch { /* ignore persistence failure */ }
}

export { theme, fontScale, initUiPreferences, toggleTheme, toggleFontScale }
