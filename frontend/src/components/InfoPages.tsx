import { ArrowRight, HeartHandshake, MessageCircle, Recycle } from 'lucide-react'
import { Link } from 'react-router-dom'
import { ItemShell } from '../items/ItemPages'

export function AboutPage() {
  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">About ShareCircle</p><h1>Useful things deserve to be shared.</h1><p>ShareCircle helps neighbors borrow, lend, donate, and exchange items so more people can use what already exists.</p></div></div>
    <div className="info-grid">
      <section className="info-card"><Recycle size={27} aria-hidden="true" /><h2>Keep items in use</h2><p>Browse nearby listings, or list something you are ready to share. Search by category, location, and availability.</p></section>
      <section className="info-card"><HeartHandshake size={27} aria-hidden="true" /><h2>Share with confidence</h2><p>Members can message each other, agree on the details, and use request and handover steps to track a borrow, donation, or exchange.</p></section>
      <section className="info-card"><MessageCircle size={27} aria-hidden="true" /><h2>Ask your community</h2><p>If you cannot find an item, post a community need. Another member can offer an item and start a conversation.</p></section>
    </div>
    <div className="info-next"><Link className="button button-primary" to="/listings">Explore items <ArrowRight size={17} aria-hidden="true" /></Link><Link className="button button-outline" to="/community-requests">Explore community needs</Link></div>
  </ItemShell>
}

export function ContactPage() {
  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Contact us</p><h1>We would like to hear from you.</h1><p>Questions, feedback, or a technical issue with ShareCircle? Send us an email.</p></div></div>
    <section className="info-card info-contact"><h2>Get in touch</h2><p>Email us at <a className="text-link" href="mailto:sharecircle.official@gmail.com">sharecircle.official@gmail.com</a>.</p><p>To report a technical issue in Gmail, describe what happened and include the page where you saw it. Please leave out passwords and verification codes.</p><a className="button button-outline" href="https://mail.google.com/mail/?view=cm&amp;fs=1&amp;to=sharecircle.official%40gmail.com&amp;su=ShareCircle%20technical%20issue" target="_blank" rel="noopener noreferrer">Report a technical issue <ArrowRight size={17} aria-hidden="true" /></a></section>
  </ItemShell>
}
