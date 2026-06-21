import { useEffect, useState } from 'react'
import {
  Plan, Subscription, TIER_VALUE, TIER_PERKS,
  getPlans, getSubscription, checkout,
} from '../api/client'

const ENTERPRISE_PRICE_RAND = 2999

function fmtDate(date: string | null) {
  return date ? new Date(date).toLocaleDateString('en-ZA', { day: 'numeric', month: 'short', year: 'numeric' }) : null
}

export default function Billing() {
  const [plans, setPlans] = useState<Plan[]>([])
  const [sub, setSub] = useState<Subscription | null>(null)
  const [loading, setLoading] = useState(true)
  const [busyTier, setBusyTier] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    Promise.all([getPlans(), getSubscription()])
      .then(([p, s]) => { setPlans(p); setSub(s) })
      .catch(() => setError('Could not load billing info.'))
      .finally(() => setLoading(false))
  }, [])

  const subscribe = async (tier: string) => {
    setBusyTier(tier)
    setError(null)
    try {
      const { authorizationUrl } = await checkout(TIER_VALUE[tier])
      window.location.href = authorizationUrl // redirect to Paystack
    } catch (err: any) {
      setError(err.response?.data ?? 'Could not start checkout.')
      setBusyTier(null)
    }
  }

  if (loading) return <p className="text-muted py-12 text-center font-mono">Loading…</p>

  const current = sub?.tier ?? 'Free'
  const isActivePaid = current !== 'Free'

  return (
    <div>
      <p className="font-mono text-[11px] uppercase tracking-[0.22em] text-muted">Rate card</p>
      <h2 className="font-display text-2xl font-bold tracking-tight text-ink mb-5">Billing &amp; plans</h2>

      {/* Current subscription */}
      <div className="bg-white border border-ink/15 rounded-xl p-4 mb-6">
        <div className="flex items-center justify-between">
          <div>
            <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted">Current plan</p>
            <p className="font-display text-xl font-extrabold text-ink">{current}</p>
          </div>
          {isActivePaid && sub?.subscriptionExpiresUtc && (
            <div className="text-right">
              <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted">Renews / expires</p>
              <p className="text-sm font-medium text-ink/80">{fmtDate(sub.subscriptionExpiresUtc)}</p>
            </div>
          )}
          {current === 'Free' && (
            <span className="font-mono text-[10px] uppercase tracking-[0.12em] px-2 py-1 rounded bg-ink/5 text-muted">5 alerts / month</span>
          )}
        </div>
      </div>

      {error && <p className="text-sm text-stamp mb-4">{error}</p>}

      {/* Plan cards */}
      <div className="grid gap-4 sm:grid-cols-3">
        {plans.map(plan => {
          const isCurrent = current === plan.tier
          const highlight = plan.tier === 'Pro'
          return (
            <div
              key={plan.tier}
              className={`rounded-xl border p-5 flex flex-col ${highlight ? 'border-signal bg-signal/[0.04]' : 'border-ink/15 bg-white'}`}
            >
              <div className="flex items-center justify-between">
                <h3 className="font-display text-2xl font-extrabold text-ink">{plan.tier}</h3>
                {highlight && (
                  <span className="font-mono text-[10px] uppercase tracking-[0.14em] text-signal">most picked</span>
                )}
              </div>
              <p className="mt-3 mb-5">
                <span className="font-display text-3xl font-extrabold tracking-tight text-ink">R{plan.priceRand.toLocaleString('en-ZA')}</span>
                <span className="font-mono text-xs text-muted"> / month</span>
              </p>

              <ul className="space-y-2.5 mb-6 flex-1">
                {(TIER_PERKS[plan.tier] ?? []).map(perk => (
                  <li key={perk} className="flex items-start gap-2 text-sm text-ink/80">
                    <span className="text-signal mt-0.5">✓</span>
                    <span>{perk}</span>
                  </li>
                ))}
              </ul>

              <button
                disabled={isCurrent || busyTier !== null}
                onClick={() => subscribe(plan.tier)}
                className={`w-full rounded-lg py-2.5 text-sm font-semibold transition disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-ink ${
                  isCurrent
                    ? 'bg-ink/5 text-muted cursor-default'
                    : highlight
                      ? 'bg-signal text-white hover:brightness-95'
                      : 'border border-ink/20 text-ink hover:bg-ink/5'
                }`}
              >
                {isCurrent ? 'Current plan' : busyTier === plan.tier ? 'Redirecting…' : `Get ${plan.tier}`}
              </button>
            </div>
          )
        })}

        {/* Enterprise — not sold yet (compliance pack still in build). Contact sales. */}
        <div className="rounded-xl border border-ink/15 border-dashed bg-white p-5 flex flex-col">
          <div className="flex items-center justify-between">
            <h3 className="font-display text-2xl font-extrabold text-ink">Enterprise</h3>
            <span className="font-mono text-[10px] uppercase tracking-[0.14em] text-muted">by arrangement</span>
          </div>
          <p className="mt-3 mb-5">
            <span className="font-display text-3xl font-extrabold tracking-tight text-ink">R{ENTERPRISE_PRICE_RAND.toLocaleString('en-ZA')}</span>
            <span className="font-mono text-xs text-muted"> / month</span>
          </p>
          <ul className="space-y-2.5 mb-6 flex-1">
            {TIER_PERKS.Enterprise.map(perk => (
              <li key={perk} className="flex items-start gap-2 text-sm text-ink/60">
                <span className="text-muted mt-0.5">•</span>
                <span>{perk}</span>
              </li>
            ))}
          </ul>
          <a
            href="mailto:sales@tenderalert.co.za?subject=Enterprise%20plan%20enquiry"
            className="w-full rounded-lg py-2.5 text-sm font-semibold text-center border border-ink/20 text-ink hover:bg-ink/5 transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-ink"
          >
            Talk to us
          </a>
        </div>
      </div>

      <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted mt-6 text-center">
        Secure payment via Paystack · you’ll be redirected to complete checkout
      </p>
    </div>
  )
}
