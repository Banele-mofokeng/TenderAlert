import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { verifyPayment } from '../api/client'

type State = 'verifying' | 'success' | 'pending' | 'error'

export default function BillingCallback() {
  const [params] = useSearchParams()
  const [state, setState] = useState<State>('verifying')

  // Paystack returns the reference as ?reference= or ?trxref=
  const reference = params.get('reference') ?? params.get('trxref')

  useEffect(() => {
    if (!reference) {
      setState('error')
      return
    }
    verifyPayment(reference)
      .then(r => setState(r.applied ? 'success' : 'pending'))
      .catch(() => setState('error'))
  }, [reference])

  const content = {
    verifying: { icon: '⏳', title: 'Verifying payment…', body: 'One moment while we confirm your subscription.' },
    success: { icon: '✅', title: 'Payment confirmed', body: 'Your plan is now active. Enjoy unlimited alerts.' },
    pending: { icon: '⌛', title: 'Payment pending', body: "We couldn't confirm it yet. If you were charged, it will activate shortly." },
    error: { icon: '⚠️', title: 'Verification failed', body: 'We could not verify this payment. Contact support if you were charged.' },
  }[state]

  return (
    <div className="min-h-[60vh] flex items-center justify-center">
      <div className="bg-white border border-ink/15 rounded-2xl p-8 max-w-sm text-center">
        <div className="text-4xl mb-3">{content.icon}</div>
        <h2 className="font-display text-xl font-bold text-ink mb-1">{content.title}</h2>
        <p className="text-sm text-ink/60 mb-6">{content.body}</p>
        <Link to="/billing" className="inline-block bg-signal text-white rounded-lg px-4 py-2 text-sm font-semibold hover:brightness-95 transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-ink">
          Back to billing
        </Link>
      </div>
    </div>
  )
}
