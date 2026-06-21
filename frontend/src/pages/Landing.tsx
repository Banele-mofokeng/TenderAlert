import { Link } from 'react-router-dom'

/* ── Hero ledger: the raw eTenders firehose (the noise) ─────────────────── */
type Line = { ref: string; entity: string; prov: string; close: string; off?: string }

const NOISE: Line[] = [
  { ref: 'ocds-9t57fa-0481', entity: 'Dept of Water & Sanitation', prov: 'LP', close: '02 Jul', off: 'scope ≠ plumbing' },
  { ref: 'ocds-9t57fa-0479', entity: 'SANRAL', prov: 'EC', close: '04 Jul', off: 'value > your cap' },
  { ref: 'ocds-9t57fa-0476', entity: 'City of Tshwane', prov: 'GP', close: '01 Jul', off: 'closed' },
  { ref: 'ocds-9t57fa-0470', entity: 'Dept of Basic Education', prov: 'WC', close: '08 Jul', off: 'WC only' },
  { ref: 'ocds-9t57fa-0468', entity: 'Eskom Holdings', prov: 'MP', close: '11 Jul', off: 'scope ≠ plumbing' },
  { ref: 'ocds-9t57fa-0465', entity: 'PRASA', prov: 'KZN', close: '03 Jul', off: 'CIDB grade' },
  { ref: 'ocds-9t57fa-0461', entity: 'SAPS Supply Chain', prov: 'National', close: '09 Jul', off: 'scope ≠ plumbing' },
  { ref: 'ocds-9t57fa-0458', entity: 'Gauteng Prov. Treasury', prov: 'GP', close: '07 Jul', off: 'value > your cap' },
  { ref: 'ocds-9t57fa-0455', entity: 'Transnet SOC', prov: 'NW', close: '12 Jul', off: 'NW only' },
  { ref: 'ocds-9t57fa-0452', entity: 'Dept of Defence', prov: 'National', close: '05 Jul', off: 'scope ≠ plumbing' },
]

const INTAKE = [
  {
    field: 'FIELD 01 — CAPABILITY',
    title: 'Tell us what you do',
    body: 'Capabilities, CIDB grading, B-BBEE level, the provinces you serve and your contract value band. Two minutes, once.',
  },
  {
    field: 'FIELD 02 — MATCHING',
    title: 'We score every new tender',
    body: 'Each sync pulls fresh tenders from the National Treasury eTenders portal and scores them 0–100 against your profile.',
  },
  {
    field: 'FIELD 03 — DELIVERY',
    title: 'The keepers reach your WhatsApp',
    body: 'High-fit tenders arrive with a match reason and closing date. Reply VIEW for detail, STOP to pause. That is the whole job.',
  },
]

const SPEC: { name: string; does: string }[] = [
  { name: 'AI relevance score', does: 'Every tender rated 0–100 against your real capabilities, each with a one-line reason.' },
  { name: 'WhatsApp delivery', does: 'Matches and closing-soon reminders arrive where you already work. No new app to check.' },
  { name: 'Closing-date watch', does: 'Automatic nudge before a matched tender closes, so a live lead never lapses unnoticed.' },
  { name: 'Profile filters', does: 'Province, contract value and keyword gates strip out tenders you could never win.' },
  { name: 'AI bid drafting', does: 'Pro turns a match into a first-draft response — cover letter, approach, compliance checklist.' },
  { name: 'One-message opt-out', does: 'Reply STOP to pause alerts any time. POPIA-aligned by design — your data, your control.' },
]

const RATES = [
  {
    tier: 'Starter',
    price: 'R499',
    line: 'For getting found by the right tenders.',
    perks: ['Unlimited tender alerts', 'AI matching with reasons', 'WhatsApp + dashboard'],
    feature: false,
  },
  {
    tier: 'Pro',
    price: 'R1 499',
    line: 'For turning matches into submitted bids.',
    perks: ['Everything in Starter', 'AI bid response drafting', 'Priority matching'],
    feature: true,
  },
]

const focusRing = 'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-ink'

function Wordmark({ light = false }: { light?: boolean }) {
  return (
    <Link to="/" className={`flex items-center gap-2 ${focusRing} rounded`}>
      <span className="grid h-7 w-7 place-items-center rounded-sm bg-signal text-white text-sm font-bold">T</span>
      <span className={`font-display text-lg font-extrabold tracking-tight ${light ? 'text-white' : 'text-ink'}`}>
        TenderAlert
      </span>
    </Link>
  )
}

function LedgerRow({ l }: { l: Line }) {
  return (
    <div className="grid grid-cols-[auto_1fr_auto] items-center gap-3 py-[5px] font-mono text-[11px] leading-none opacity-45">
      <span className="text-muted line-through decoration-stamp/60">{l.ref}</span>
      <span className="truncate text-ink line-through decoration-stamp/60">{l.entity}</span>
      <span className="text-stamp">✕ {l.off}</span>
    </div>
  )
}

export default function Landing() {
  return (
    <div className="min-h-screen bg-paper text-ink antialiased">
      {/* Masthead */}
      <header className="sticky top-0 z-30 border-b border-ink/10 bg-paper/85 backdrop-blur">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-5 py-3">
          <Wordmark />
          <div className="hidden items-center gap-6 font-mono text-[11px] uppercase tracking-[0.18em] text-muted md:flex">
            <a href="#how" className={`hover:text-ink ${focusRing} rounded`}>How it works</a>
            <a href="#spec" className={`hover:text-ink ${focusRing} rounded`}>Capabilities</a>
            <a href="#rates" className={`hover:text-ink ${focusRing} rounded`}>Rates</a>
          </div>
          <div className="flex items-center gap-2">
            <Link to="/login" className={`rounded-md px-3 py-2 text-sm font-medium text-ink hover:bg-ink/5 ${focusRing}`}>
              Sign in
            </Link>
            <Link
              to="/login?mode=register"
              className={`rounded-md bg-signal px-4 py-2 text-sm font-semibold text-white transition hover:brightness-95 ${focusRing}`}
            >
              Get started
            </Link>
          </div>
        </div>
      </header>

      {/* Hero */}
      <section className="mx-auto grid max-w-6xl items-center gap-12 px-5 pb-20 pt-14 lg:grid-cols-[1.05fr_0.95fr] lg:pt-20">
        <div>
          <p className="flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.22em] text-muted">
            <span className="h-1.5 w-1.5 rounded-full bg-signal animate-signal" />
            Government tender intelligence · South Africa
          </p>
          <h1 className="mt-5 font-display text-5xl font-extrabold leading-[0.98] tracking-tight text-ink sm:text-6xl">
            250 tenders a day.
            <br />
            <span className="text-signal">Three are yours.</span>
          </h1>
          <p className="mt-6 max-w-md text-lg leading-relaxed text-ink/70">
            TenderAlert reads the whole eTenders portal, scores each tender against what your business
            actually does, and sends only the keepers to your WhatsApp.
          </p>
          <div className="mt-8 flex flex-wrap items-center gap-3">
            <Link
              to="/login?mode=register"
              className={`rounded-lg bg-signal px-6 py-3 font-semibold text-white transition hover:brightness-95 ${focusRing}`}
            >
              Start matching free
            </Link>
            <a
              href="#how"
              className={`rounded-lg border border-ink/20 px-6 py-3 font-semibold text-ink transition hover:bg-ink/5 ${focusRing}`}
            >
              See how it works
            </a>
          </div>
          <p className="mt-4 font-mono text-[11px] uppercase tracking-[0.16em] text-muted">
            5 matches / month free · no card required
          </p>
        </div>

        {/* Signature: the noise → signal ledger */}
        <div className="animate-resolve">
          <div className="overflow-hidden rounded-xl border border-ink/15 bg-white shadow-[0_24px_60px_-30px_rgba(15,42,67,0.45)]">
            {/* feed header */}
            <div className="flex items-center justify-between border-b border-ink/10 px-4 py-2.5 font-mono text-[11px] uppercase tracking-[0.16em] text-muted">
              <span className="flex items-center gap-2">
                <span className="h-1.5 w-1.5 rounded-full bg-signal animate-signal" />
                eTenders feed · live
              </span>
              <span>247 today</span>
            </div>

            {/* the noise: scrolling rejected tenders */}
            <div className="relative h-44 overflow-hidden px-4 ledger-mask">
              <div className="animate-ledger">
                {[...NOISE, ...NOISE].map((l, i) => (
                  <LedgerRow key={i} l={l} />
                ))}
              </div>
            </div>

            {/* the resolve */}
            <div className="border-t border-dashed border-ink/15 bg-paper/60 px-4 py-2 text-center font-mono text-[11px] uppercase tracking-[0.16em] text-signal">
              ↓ 1 matched to your profile
            </div>

            {/* the signal: clean WhatsApp card */}
            <div className="p-4">
              <div className="rounded-lg rounded-tl-sm border border-signal/30 bg-signal/[0.06] p-3.5 text-sm leading-relaxed">
                <p className="flex items-center justify-between font-mono text-[11px] uppercase tracking-[0.12em] text-signal">
                  <span>● new match · 88% fit</span>
                  <span className="text-muted">now</span>
                </p>
                <p className="mt-2 font-semibold text-ink">Supply &amp; install of plumbing — municipal buildings</p>
                <p className="mt-1 font-mono text-[11px] text-muted">
                  ocds-9t57fa-0473 · City of Johannesburg · GP
                </p>
                <p className="mt-1 font-mono text-[11px] text-stamp">⏰ closes 14 Jul 2026</p>
                <p className="mt-2 text-ink/80">💡 Matches your plumbing capability and Gauteng service area.</p>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* Sync-log ledger line — a real procurement run, not a stat block */}
      <section className="border-y border-ink/10 bg-ink">
        <div className="mx-auto max-w-6xl overflow-x-auto px-5 py-4">
          <div className="flex min-w-max items-center gap-4 font-mono text-[11px] uppercase tracking-[0.16em] text-white/55">
            <span className="text-white/40">last sync</span>
            <span className="text-white">06:00 SAST</span>
            <span className="text-white/20">│</span>
            <span className="text-white">251</span> ingested
            <span className="text-white/20">│</span>
            <span className="text-white">248</span> filtered out
            <span className="text-white/20">│</span>
            <span className="text-signal">3 matched → you</span>
          </div>
        </div>
      </section>

      {/* How it works — an intake form (real sequence) */}
      <section id="how" className="mx-auto max-w-6xl px-5 py-20">
        <p className="font-mono text-[11px] uppercase tracking-[0.22em] text-muted">The intake</p>
        <h2 className="mt-2 max-w-2xl font-display text-3xl font-bold tracking-tight text-ink sm:text-4xl">
          From signup to your first match in minutes
        </h2>
        <div className="mt-10 border-t border-ink/15">
          {INTAKE.map(s => (
            <div
              key={s.field}
              className="grid gap-4 border-b border-ink/15 py-7 md:grid-cols-[200px_1fr] md:gap-10"
            >
              <p className="font-mono text-[11px] uppercase tracking-[0.16em] text-stamp">{s.field}</p>
              <div>
                <h3 className="font-display text-xl font-bold text-ink">{s.title}</h3>
                <p className="mt-2 max-w-xl leading-relaxed text-ink/70">{s.body}</p>
              </div>
            </div>
          ))}
        </div>
      </section>

      {/* Capabilities — a spec sheet */}
      <section id="spec" className="border-y border-ink/10 bg-white">
        <div className="mx-auto max-w-6xl px-5 py-20">
          <p className="font-mono text-[11px] uppercase tracking-[0.22em] text-muted">Specification</p>
          <h2 className="mt-2 font-display text-3xl font-bold tracking-tight text-ink sm:text-4xl">
            What you get, line by line
          </h2>
          <div className="mt-10 overflow-hidden rounded-lg border border-ink/15">
            <div className="grid grid-cols-[1fr] sm:grid-cols-[240px_1fr]">
              <div className="hidden border-b border-ink/15 bg-paper px-5 py-3 font-mono text-[11px] uppercase tracking-[0.16em] text-muted sm:block">
                Capability
              </div>
              <div className="hidden border-b border-l border-ink/15 bg-paper px-5 py-3 font-mono text-[11px] uppercase tracking-[0.16em] text-muted sm:block">
                What it does
              </div>
              {SPEC.map((row, i) => (
                <div key={row.name} className="contents">
                  <div
                    className={`flex items-center gap-2 px-5 py-4 font-display font-bold text-ink ${
                      i ? 'border-t border-ink/10' : ''
                    } sm:border-t sm:border-ink/10`}
                  >
                    <span className="text-signal">▸</span>
                    {row.name}
                  </div>
                  <div className="border-t border-ink/10 px-5 py-4 leading-relaxed text-ink/70 sm:border-l">
                    {row.does}
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>
      </section>

      {/* Rates */}
      <section id="rates" className="mx-auto max-w-6xl px-5 py-20">
        <p className="font-mono text-[11px] uppercase tracking-[0.22em] text-muted">Rate card</p>
        <h2 className="mt-2 font-display text-3xl font-bold tracking-tight text-ink sm:text-4xl">
          Start free. Pay when you’re winning.
        </h2>
        <p className="mt-3 max-w-md text-ink/70">Five matches a month, free, no card. Upgrade once the work starts landing.</p>

        <div className="mt-10 grid gap-5 sm:grid-cols-2">
          {RATES.map(r => (
            <div
              key={r.tier}
              className={`flex flex-col rounded-xl border p-6 ${
                r.feature ? 'border-signal bg-signal/[0.04]' : 'border-ink/15 bg-white'
              }`}
            >
              <div className="flex items-center justify-between">
                <h3 className="font-display text-2xl font-extrabold text-ink">{r.tier}</h3>
                {r.feature && (
                  <span className="font-mono text-[10px] uppercase tracking-[0.16em] text-signal">most picked</span>
                )}
              </div>
              <p className="mt-1 text-sm text-ink/60">{r.line}</p>
              <p className="mt-5">
                <span className="font-display text-4xl font-extrabold tracking-tight text-ink">{r.price}</span>
                <span className="font-mono text-xs text-muted"> / month</span>
              </p>
              <ul className="mt-6 flex-1 space-y-2.5">
                {r.perks.map(p => (
                  <li key={p} className="flex items-start gap-2 text-sm text-ink/80">
                    <span className="mt-0.5 text-signal">✓</span>
                    {p}
                  </li>
                ))}
              </ul>
              <Link
                to="/login?mode=register"
                className={`mt-7 rounded-lg py-2.5 text-center text-sm font-semibold transition ${focusRing} ${
                  r.feature
                    ? 'bg-signal text-white hover:brightness-95'
                    : 'border border-ink/20 text-ink hover:bg-ink/5'
                }`}
              >
                Get {r.tier}
              </Link>
            </div>
          ))}
        </div>
        <p className="mt-5 font-mono text-[11px] uppercase tracking-[0.14em] text-muted">
          Enterprise — volume + compliance-pack assembly · by arrangement ·{' '}
          <a href="mailto:sales@tenderalert.co.za" className={`text-ink hover:underline ${focusRing} rounded`}>
            talk to us
          </a>
        </p>
      </section>

      {/* Closing */}
      <section className="border-t border-ink/10 bg-ink">
        <div className="mx-auto max-w-6xl px-5 py-20 text-center">
          <h2 className="mx-auto max-w-2xl font-display text-3xl font-extrabold leading-tight tracking-tight text-white sm:text-4xl">
            Stop reading the gazette. Start reading <span className="text-signal">your three.</span>
          </h2>
          <Link
            to="/login?mode=register"
            className={`mt-8 inline-block rounded-lg bg-signal px-8 py-3.5 font-semibold text-white transition hover:brightness-95 ${focusRing}`}
          >
            Create your free account
          </Link>
        </div>
      </section>

      {/* Footer */}
      <footer className="bg-ink text-white/60">
        <div className="mx-auto flex max-w-6xl flex-col items-center justify-between gap-4 border-t border-white/10 px-5 py-8 font-mono text-[11px] uppercase tracking-[0.14em] sm:flex-row">
          <Wordmark light />
          <p>© {new Date().getFullYear()} TenderAlert · built for SA SMMEs</p>
          <Link to="/login" className={`text-white hover:underline ${focusRing} rounded`}>
            Sign in
          </Link>
        </div>
      </footer>
    </div>
  )
}
