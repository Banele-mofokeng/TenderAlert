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

  if (loading) return <p className="text-gray-400 py-12 text-center">Loading…</p>

  const current = sub?.tier ?? 'Free'
  const isActivePaid = current !== 'Free'

  return (
    <div>
      <h2 className="text-xl font-bold text-gray-800 mb-1">Billing & Plans</h2>
      <p className="text-sm text-gray-500 mb-6">Upgrade to unlock unlimited alerts and AI tools.</p>

      {/* Current subscription */}
      <div className="bg-white border rounded-xl p-4 mb-6">
        <div className="flex items-center justify-between">
          <div>
            <p className="text-sm text-gray-400">Current plan</p>
            <p className="text-lg font-bold text-brand-700">{current}</p>
          </div>
          {isActivePaid && sub?.subscriptionExpiresUtc && (
            <div className="text-right">
              <p className="text-sm text-gray-400">Renews / expires</p>
              <p className="text-sm font-medium text-gray-700">{fmtDate(sub.subscriptionExpiresUtc)}</p>
            </div>
          )}
          {current === 'Free' && (
            <span className="text-xs px-2 py-1 rounded-full bg-gray-100 text-gray-500">5 alerts / month</span>
          )}
        </div>
      </div>

      {error && <p className="text-sm text-red-600 mb-4">{error}</p>}

      {/* Plan cards */}
      <div className="grid gap-4 sm:grid-cols-3">
        {plans.map(plan => {
          const isCurrent = current === plan.tier
          const highlight = plan.tier === 'Pro'
          return (
            <div
              key={plan.tier}
              className={`bg-white border rounded-xl p-5 flex flex-col ${highlight ? 'border-brand-700 ring-1 ring-brand-700' : ''}`}
            >
              {highlight && (
                <span className="self-start text-xs font-medium px-2 py-0.5 rounded-full bg-brand-50 text-brand-700 mb-2">
                  Most popular
                </span>
              )}
              <h3 className="text-lg font-bold text-gray-800">{plan.tier}</h3>
              <p className="mt-1 mb-4">
                <span className="text-2xl font-bold text-gray-900">R{plan.priceRand.toLocaleString('en-ZA')}</span>
                <span className="text-sm text-gray-400"> / month</span>
              </p>

              <ul className="space-y-2 mb-6 flex-1">
                {(TIER_PERKS[plan.tier] ?? []).map(perk => (
                  <li key={perk} className="flex items-start gap-2 text-sm text-gray-600">
                    <span className="text-green-600 mt-0.5">✓</span>
                    <span>{perk}</span>
                  </li>
                ))}
              </ul>

              <button
                disabled={isCurrent || busyTier !== null}
                onClick={() => subscribe(plan.tier)}
                className={`w-full rounded-lg py-2 text-sm font-medium transition disabled:opacity-50 ${
                  isCurrent
                    ? 'bg-gray-100 text-gray-500 cursor-default'
                    : 'bg-brand-700 text-white hover:bg-brand-900'
                }`}
              >
                {isCurrent ? 'Current plan' : busyTier === plan.tier ? 'Redirecting…' : `Upgrade to ${plan.tier}`}
              </button>
            </div>
          )
        })}

        {/* Enterprise — not sold yet (compliance pack still in build). Contact sales. */}
        <div className="bg-white border rounded-xl p-5 flex flex-col opacity-90">
          <span className="self-start text-xs font-medium px-2 py-0.5 rounded-full bg-gray-100 text-gray-500 mb-2">
            Coming soon
          </span>
          <h3 className="text-lg font-bold text-gray-800">Enterprise</h3>
          <p className="mt-1 mb-4">
            <span className="text-2xl font-bold text-gray-900">R{ENTERPRISE_PRICE_RAND.toLocaleString('en-ZA')}</span>
            <span className="text-sm text-gray-400"> / month</span>
          </p>
          <ul className="space-y-2 mb-6 flex-1">
            {TIER_PERKS.Enterprise.map(perk => (
              <li key={perk} className="flex items-start gap-2 text-sm text-gray-600">
                <span className="text-gray-400 mt-0.5">•</span>
                <span>{perk}</span>
              </li>
            ))}
          </ul>
          <a
            href="mailto:sales@tenderalert.co.za?subject=Enterprise%20plan%20enquiry"
            className="w-full rounded-lg py-2 text-sm font-medium text-center border border-gray-300 text-gray-600 hover:bg-gray-50 transition"
          >
            Contact sales
          </a>
        </div>
      </div>

      <p className="text-xs text-gray-400 mt-6 text-center">
        Secure payment via Paystack. You'll be redirected to complete your subscription.
      </p>
    </div>
  )
}
