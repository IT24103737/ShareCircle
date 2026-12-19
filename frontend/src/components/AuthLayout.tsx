import { ArrowLeft, Eye, EyeOff } from 'lucide-react'
import { useId, useState } from 'react'
import type { ComponentPropsWithoutRef, ReactNode } from 'react'
import { Link } from 'react-router-dom'

export function Brand() {
  return (
    <Link className="brand" to="/" aria-label="ShareCircle home">
      <span className="brand-mark"><svg viewBox="0 0 48 48" fill="none" aria-hidden="true">
        <path d="M33.8 13.3A15 15 0 1 0 38.2 28" stroke="currentColor" strokeWidth="3.6" strokeLinecap="round" />
        <path d="M31.2 12.4c3.2-4.2 7.9-5.4 11.8-4.7-.2 5.7-2.7 10.2-7.4 11.7-2.4.8-5 .6-7.1-.4.1-2.5 1-4.7 2.7-6.6Z" fill="currentColor" />
        <path d="M25.8 23.3c3.2-5.1 6.4-7.5 10.9-9.8" stroke="var(--brand-mark-bg)" strokeWidth="1.8" strokeLinecap="round" />
      </svg></span>
      <span className="brand-wordmark"><span className="brand-word-share">Share</span><span className="brand-word-circle">Circle</span></span>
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
