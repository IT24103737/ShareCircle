import { useEffect, useState } from 'react'
import { Moon, Sun } from 'lucide-react'
import './theme-preview.css'

type Theme = 'forest' | 'slate'
const storageKey = 'sharecircle-appearance'

function savedTheme(): Theme {
  try { return localStorage.getItem(storageKey) === 'slate' ? 'slate' : 'forest' }
  catch { return 'forest' }
}

const themes: { id: Theme; label: string; colors: string[] }[] = [
  { id: 'forest', label: 'Forest', colors: ['#0d1915', '#1b2b23', '#c0edca'] },
  { id: 'slate', label: 'Slate + Sage (light)', colors: ['#f2f5f3', '#ffffff', '#3e6c67'] },
]

export function ThemePreview() {
  const [theme, setTheme] = useState<Theme>(savedTheme)
  const [open, setOpen] = useState(false)

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    return () => { delete document.documentElement.dataset.theme }
  }, [theme])

  function chooseTheme(value: Theme) {
    setTheme(value)
    setOpen(false)
    try { localStorage.setItem(storageKey, value) } catch { /* Appearance still changes for this page. */ }
  }

  return (
    <aside className="theme-preview" aria-label="Appearance settings">
      {open && (
        <div className="theme-preview-panel" id="theme-preview-options">
          <strong>Appearance</strong>
          <p>Choose your preferred view for this browser.</p>
          <div className="theme-preview-options">
            {themes.map((option) => (
              <button
                className="theme-preview-option"
                type="button"
                key={option.id}
                aria-pressed={theme === option.id}
                onClick={() => chooseTheme(option.id)}
              >
                <span className="theme-preview-swatches" aria-hidden="true">
                  {option.colors.map((color) => <span key={color} style={{ backgroundColor: color }} />)}
                </span>
                {option.label}
              </button>
            ))}
          </div>
        </div>
      )}
      <button className="theme-preview-toggle" type="button" aria-expanded={open} aria-controls="theme-preview-options" onClick={() => setOpen(!open)}>
        {theme === 'forest' ? <Moon size={18} aria-hidden="true" /> : <Sun size={18} aria-hidden="true" />} Appearance
      </button>
    </aside>
  )
}
