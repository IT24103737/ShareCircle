import { ArrowLeft, Eye, EyeOff, Repeat2 } from 'lucide-react'
import { useId, useState } from 'react'
import type { ComponentPropsWithoutRef, ReactNode } from 'react'
import { Link } from 'react-router-dom'

export function Brand() {
  return (
    <Link className="brand" to="/" aria-label="ShareCircle home">
      <span className="brand-mark"><Repeat2 size={23} strokeWidth={2.3} aria-hidden="true" /></span>
      <span>Share<span>Circle</span></span>
    </Link>
  )
}

export function AuthLayout({ title, description, children, back }: {
  title: string
  description?: string
  children: ReactNode
  back?: ReactNode
}) {
  return (
    <div className="page auth-page">
      <header className="site-header">
        <Brand />
        <Link className="header-link" to="/"><ArrowLeft size={16} aria-hidden="true" /> Back to home</Link>
      </header>
      <main className="auth-layout">
        <section className="auth-content" aria-labelledby="auth-title">
          {back}
          <h1 id="auth-title">{title}</h1>
          {description && <p className="auth-description">{description}</p>}
          {children}
        </section>
        <aside className="community-photo auth-photo">
          <p>Share more.<br />Waste less.</p>
        </aside>
      </main>
    </div>
  )
}

type FieldProps = ComponentPropsWithoutRef<'input'> & { label: string; hint?: string }

export function Field({ label, hint, ...input }: FieldProps) {
  const id = useId()
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input {...input} id={id} aria-describedby={hint ? `${id}-hint` : undefined} />
      {hint && <small id={`${id}-hint`}>{hint}</small>}
    </div>
  )
}

export function PasswordField({ label, hint, ...input }: FieldProps) {
  const id = useId()
  const [visible, setVisible] = useState(false)
  const Icon = visible ? EyeOff : Eye

  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <div className="password-input">
        <input {...input} id={id} type={visible ? 'text' : 'password'} aria-describedby={hint ? `${id}-hint` : undefined} />
        <button type="button" aria-label={`${visible ? 'Hide' : 'Show'} ${label.toLowerCase()}`} onClick={() => setVisible(!visible)}>
          <Icon size={19} aria-hidden="true" />
        </button>
      </div>
      {hint && <small id={`${id}-hint`}>{hint}</small>}
    </div>
  )
}

export function FormMessages({ errors = [], notice }: { errors?: string[]; notice?: string }) {
  return (
    <>
      {errors.length > 0 && <div className="form-message form-error" role="alert">
        {errors.map((error) => <p key={error}>{error}</p>)}
      </div>}
      {notice && <p className="form-message form-notice" role="status">{notice}</p>}
    </>
  )
}
