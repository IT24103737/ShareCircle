import { useEffect, useState } from 'react'
import { Palette } from 'lucide-react'
import './theme-preview.css'

type Theme = 'forest' | 'warm' | 'coastal' | 'slate'

const themes: { id: Theme; label: string; colors: string[] }[] = [
  { id: 'forest', label: 'Forest', colors: ['#0d1915', '#1b2b23', '#c0edca'] },
  { id: 'warm', label: 'Warm Ivory', colors: ['#f5f2e9', '#ffffff', '#1f5a43'] },
  { id: 'coastal', label: 'Coastal Teal', colors: ['#0e2023', '#193237', '#7edcc6'] },
  { id: 'slate', label: 'Slate + Sage', colors: ['#f2f5f3', '#ffffff', '#3e6c67'] },
]

export function ThemePreview() {
  const [theme, setTheme] = useState<Theme>('forest')
  const [open, setOpen] = useState(false)

  useEffect(() => {
    document.documentElement.dataset.theme = theme
    return () => { delete document.documentElement.dataset.theme }
  }, [theme])

  return (
    <aside className="theme-preview" aria-label="Development color preview">
      {open && (
        <div className="theme-preview-panel" id="theme-preview-options">
          <strong>Preview colors</strong>
          <p>Local preview only. Refresh to reset.</p>
          <div className="theme-preview-options">
            {themes.map((option) => (
              <button
                className="theme-preview-option"
                type="button"
                key={option.id}
                aria-pressed={theme === option.id}
                onClick={() => { setTheme(option.id); setOpen(false) }}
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
        <Palette size={18} aria-hidden="true" /> Preview colors
      </button>
    </aside>
  )
}
