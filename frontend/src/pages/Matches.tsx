import { useEffect, useState } from 'react'
import {
  getMatches, getTender, setMatchStatus, getBidDraft, createBidDraft,
  getSubscription, TIER_VALUE, TenderMatch, TenderDetail,
} from '../api/client'
import { useAppStore } from '../store/useAppStore'

const STATUS_LABELS: Record<number, string> = {
  0: 'New', 1: 'Viewed', 2: 'Interested', 3: 'Dismissed', 4: 'Applied',
}

const STATUS_COLORS: Record<number, string> = {
  0: 'bg-blue-50 text-blue-700',
  1: 'bg-gray-100 text-gray-600',
  2: 'bg-green-50 text-green-700',
  3: 'bg-red-50 text-red-600',
  4: 'bg-purple-50 text-purple-700',
}

function scoreColor(score: number) {
  if (score >= 80) return 'bg-green-100 text-green-700'
  if (score >= 65) return 'bg-amber-50 text-amber-700'
  return 'bg-gray-100 text-gray-500'
}

function scoreBarColor(score: number) {
  if (score >= 80) return 'bg-green-500'
  if (score >= 65) return 'bg-amber-400'
  return 'bg-gray-300'
}

function daysLeft(endDate: string | null): { label: string; urgent: boolean } {
  if (!endDate) return { label: 'No deadline', urgent: false }
  const days = Math.ceil((new Date(endDate).getTime() - Date.now()) / 86400000)
  if (days < 0) return { label: 'Closed', urgent: false }
  if (days === 0) return { label: 'Closes today!', urgent: true }
  if (days <= 3) return { label: `${days} day${days === 1 ? '' : 's'} left`, urgent: true }
  return { label: `${days} days left`, urgent: false }
}

function fmt(date: string | null | undefined) {
  return date ? new Date(date).toLocaleDateString('en-ZA', { day: 'numeric', month: 'short', year: 'numeric' }) : null
}

function DetailRow({ label, value }: { label: string; value: string | null | undefined }) {
  if (!value) return null
  return (
    <div className="grid grid-cols-[140px_1fr] gap-2 text-sm py-1 border-b border-gray-100">
      <span className="text-gray-400 font-medium">{label}</span>
      <span className="text-gray-800">{value}</span>
    </div>
  )
}

function MatchCard({ m, isPro, onStatusChange }: { m: TenderMatch; isPro: boolean; onStatusChange: (id: string, status: number) => void }) {
  const [expanded, setExpanded] = useState(false)
  const [detail, setDetail] = useState<TenderDetail | null>(null)
  const [loadingDetail, setLoadingDetail] = useState(false)

  // AI bid draft (Pro)
  const [draftOpen, setDraftOpen] = useState(false)
  const [draft, setDraft] = useState<string | null>(null)
  const [draftLoaded, setDraftLoaded] = useState(false)
  const [draftBusy, setDraftBusy] = useState(false)
  const [draftError, setDraftError] = useState<string | null>(null)
  const [copied, setCopied] = useState(false)

  const toggle = async () => {
    if (!expanded && !detail) {
      setLoadingDetail(true)
      try {
        setDetail(await getTender(m.tender.id))
      } finally {
        setLoadingDetail(false)
      }
    }
    setExpanded(e => !e)
  }

  const openDraft = async () => {
    if (draftOpen) { setDraftOpen(false); return }
    setDraftOpen(true)
    if (!draftLoaded) {
      setDraftBusy(true)
      setDraftError(null)
      try {
        const existing = await getBidDraft(m.id)
        setDraft(existing.draft)
      } catch {
        // no draft yet / fetch failed — user can still generate
      } finally {
        setDraftLoaded(true)
        setDraftBusy(false)
      }
    }
  }

  const generate = async () => {
    setDraftBusy(true)
    setDraftError(null)
    try {
      const res = await createBidDraft(m.id)
      setDraft(res.draft)
    } catch (e: any) {
      setDraftError(e.response?.status === 503
        ? 'AI is busy — try again shortly.'
        : 'Could not generate the draft.')
    } finally {
      setDraftBusy(false)
    }
  }

  const copyDraft = async () => {
    if (!draft) return
    await navigator.clipboard.writeText(draft)
    setCopied(true)
    setTimeout(() => setCopied(false), 1500)
  }

  const dl = daysLeft(m.tender.tenderPeriodEnd)

  return (
    <div className="bg-white border rounded-xl overflow-hidden">
      {/* Header */}
      <div className="p-4">
        <div className="flex items-start justify-between gap-4">
          {/* Score */}
          <div className="shrink-0 text-center w-14">
            <span className={`text-lg font-bold px-2 py-0.5 rounded-lg ${scoreColor(m.score)}`}>
              {m.score}%
            </span>
            <div className="mt-1.5 h-1.5 w-14 bg-gray-100 rounded-full overflow-hidden">
              <div className={`h-full rounded-full ${scoreBarColor(m.score)}`} style={{ width: `${m.score}%` }} />
            </div>
          </div>

          {/* Main info */}
          <div className="flex-1 min-w-0">
            <div className="flex flex-wrap items-center gap-2 mb-1">
              <span className={`text-xs font-medium px-2 py-0.5 rounded-full ${STATUS_COLORS[m.status]}`}>
                {STATUS_LABELS[m.status]}
              </span>
              {dl.urgent && (
                <span className="text-xs font-medium px-2 py-0.5 rounded-full bg-red-100 text-red-700">
                  ⚠ {dl.label}
                </span>
              )}
              {m.alertSent && (
                <span className="text-xs text-gray-400">📱 Alert sent</span>
              )}
            </div>
            <h3 className="font-semibold text-gray-800 leading-snug">{m.tender.title}</h3>
            <p className="text-sm text-gray-500 mt-0.5">
              {m.tender.procuringEntityName} · {m.tender.province ?? 'National'}
            </p>
            <div className="flex flex-wrap gap-3 mt-1 text-xs text-gray-400">
              {!dl.urgent && m.tender.tenderPeriodEnd && (
                <span>⏰ {dl.label}</span>
              )}
              <span>Matched {fmt(m.createdUtc)}</span>
            </div>
          </div>
        </div>

        {/* AI reason */}
        {m.reason && (
          <div className="mt-3 bg-brand-50 border border-brand-100 rounded-lg px-3 py-2">
            <p className="text-sm text-brand-800">💡 {m.reason}</p>
          </div>
        )}

        {/* Briefing + value row */}
        <div className="flex flex-wrap gap-2 mt-3">
          {m.tender.hasBriefingSession && (
            <span className={`text-xs px-2 py-0.5 rounded-full ${m.tender.briefingCompulsory ? 'bg-red-50 text-red-700' : 'bg-amber-50 text-amber-700'}`}>
              📋 Briefing{m.tender.briefingCompulsory ? ' (COMPULSORY)' : ''}
            </span>
          )}
        </div>

        {/* Action buttons */}
        <div className="flex items-center gap-2 mt-3 pt-3 border-t border-gray-50">
          {[2, 4, 1, 3].map(status => (
            <button
              key={status}
              onClick={() => onStatusChange(m.id, status)}
              className={`text-xs px-3 py-1 rounded-full border transition ${
                m.status === status
                  ? 'bg-brand-700 text-white border-brand-700'
                  : 'text-gray-500 border-gray-200 hover:bg-gray-50'
              }`}
            >
              {STATUS_LABELS[status]}
            </button>
          ))}
          {isPro ? (
            <button
              onClick={openDraft}
              className="ml-auto text-xs font-medium text-brand-700 hover:underline"
            >
              ✨ {draftOpen ? 'Hide draft' : 'AI bid draft'}
            </button>
          ) : (
            <a
              href="/billing"
              title="Upgrade to Pro to draft a bid response with AI"
              className="ml-auto text-xs font-medium text-gray-400 hover:text-brand-700"
            >
              ✨ AI bid draft (Pro)
            </a>
          )}
          <button
            onClick={toggle}
            className={`text-xs text-brand-700 hover:underline ${isPro ? '' : 'ml-auto'}`}
          >
            {expanded ? '▲ Less detail' : '▼ Full tender'}
          </button>
        </div>

        {/* AI bid draft panel (Pro) */}
        {isPro && draftOpen && (
          <div className="mt-3 pt-3 border-t border-gray-100">
            {draftBusy && !draft ? (
              <p className="text-sm text-gray-400 py-3 text-center">
                {draftLoaded ? 'Generating draft… this can take ~20s.' : 'Loading…'}
              </p>
            ) : draft ? (
              <>
                <div className="flex items-center gap-3 mb-2">
                  <button onClick={copyDraft} className="text-xs px-3 py-1 rounded-full border border-gray-200 text-gray-600 hover:bg-gray-50">
                    {copied ? '✓ Copied' : 'Copy'}
                  </button>
                  <button onClick={generate} disabled={draftBusy} className="text-xs px-3 py-1 rounded-full border border-gray-200 text-gray-600 hover:bg-gray-50 disabled:opacity-50">
                    {draftBusy ? 'Regenerating…' : 'Regenerate'}
                  </button>
                  <span className="text-xs text-gray-400">AI draft — review &amp; edit before submitting.</span>
                </div>
                <pre className="whitespace-pre-wrap break-words text-sm text-gray-800 bg-gray-50 border rounded-lg p-3 max-h-96 overflow-auto font-sans">
                  {draft}
                </pre>
              </>
            ) : (
              <div className="text-center py-3">
                <p className="text-sm text-gray-500 mb-2">No draft yet for this tender.</p>
                <button onClick={generate} disabled={draftBusy} className="text-sm px-4 py-1.5 rounded-lg bg-brand-700 text-white hover:bg-brand-900 disabled:opacity-50">
                  {draftBusy ? 'Generating…' : '✨ Generate bid draft'}
                </button>
              </div>
            )}
            {draftError && <p className="text-sm text-red-600 mt-2">{draftError}</p>}
          </div>
        )}
      </div>

      {/* Expanded tender detail */}
      {expanded && (
        <div className="border-t bg-gray-50 px-4 py-4">
          {loadingDetail ? (
            <p className="text-sm text-gray-400 py-4 text-center">Loading…</p>
          ) : detail ? (
            <div className="space-y-0.5">
              {detail.description && (
                <div className="mb-3">
                  <p className="text-xs text-gray-400 font-medium mb-1">Description</p>
                  <p className="text-sm text-gray-700 leading-relaxed">{detail.description}</p>
                </div>
              )}
              <DetailRow label="Status" value={detail.status} />
              <DetailRow label="Category" value={[detail.category, detail.mainProcurementCategory].filter(Boolean).join(' / ')} />
              <DetailRow label="Province" value={detail.province ?? 'National'} />
              <DetailRow label="Delivery location" value={detail.deliveryLocation} />
              <DetailRow label="Estimated value" value={detail.estimatedValue ? `${detail.currency ?? 'ZAR'} ${detail.estimatedValue.toLocaleString('en-ZA')}` : null} />
              <DetailRow label="Opens" value={fmt(detail.tenderPeriodStart)} />
              <DetailRow label="Closes" value={fmt(detail.tenderPeriodEnd)} />
              <DetailRow label="Procuring entity" value={detail.procuringEntityName ?? detail.buyerName} />
              {detail.hasBriefingSession && (
                <>
                  <DetailRow label="Briefing date" value={fmt(detail.briefingDate)} />
                  <DetailRow label="Briefing venue" value={detail.briefingVenue} />
                  <DetailRow label="Briefing type" value={detail.briefingCompulsory ? 'COMPULSORY' : 'Optional'} />
                </>
              )}
              <DetailRow label="Eligibility" value={detail.eligibilityCriteria} />
              <DetailRow label="Special conditions" value={detail.specialConditions} />
              <DetailRow label="Contact" value={[detail.contactName, detail.contactEmail, detail.contactPhone].filter(Boolean).join(' · ')} />
            </div>
          ) : null}
        </div>
      )}
    </div>
  )
}

const STATUS_TABS = [
  { label: 'All', value: -1 },
  { label: 'New', value: 0 },
  { label: 'Interested', value: 2 },
  { label: 'Applied', value: 4 },
  { label: 'Viewed', value: 1 },
  { label: 'Dismissed', value: 3 },
]

export default function Matches() {
  const { profile } = useAppStore()
  const [matches, setMatches] = useState<TenderMatch[]>([])
  const [loading, setLoading] = useState(false)
  const [statusTab, setStatusTab] = useState(-1)
  const [minScore, setMinScore] = useState(0)
  const [isPro, setIsPro] = useState(false)

  const load = async () => {
    if (!profile?.id) return
    setLoading(true)
    try {
      setMatches(await getMatches(profile.id))
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [profile?.id]) // eslint-disable-line react-hooks/exhaustive-deps

  useEffect(() => {
    getSubscription()
      .then(s => setIsPro(TIER_VALUE[s.tier] >= TIER_VALUE.Pro))
      .catch(() => setIsPro(false))
  }, [])

  const updateStatus = async (id: string, status: number) => {
    await setMatchStatus(id, status)
    setMatches(ms => ms.map(m => m.id === id ? { ...m, status } : m))
  }

  if (!profile?.id) {
    return (
      <p className="text-gray-500 py-12 text-center">
        Set up your <a href="/profile" className="text-brand-700 underline">company profile</a> first.
      </p>
    )
  }

  const filtered = matches
    .filter(m => statusTab === -1 || m.status === statusTab)
    .filter(m => m.score >= minScore)

  const counts = STATUS_TABS.reduce<Record<number, number>>((acc, t) => {
    acc[t.value] = t.value === -1 ? matches.length : matches.filter(m => m.status === t.value).length
    return acc
  }, {})

  return (
    <div>
      <div className="flex items-center justify-between mb-4">
        <h2 className="text-xl font-bold text-gray-800">
          Matches <span className="text-gray-400 font-normal text-base">for {profile.companyName}</span>
        </h2>
        <button onClick={load} className="text-sm text-brand-700 hover:underline">Refresh</button>
      </div>

      {/* Status tabs */}
      <div className="flex flex-wrap gap-1 mb-4">
        {STATUS_TABS.map(t => (
          <button
            key={t.value}
            onClick={() => setStatusTab(t.value)}
            className={`text-sm px-3 py-1.5 rounded-full border transition ${
              statusTab === t.value
                ? 'bg-brand-700 text-white border-brand-700'
                : 'text-gray-600 border-gray-200 hover:bg-gray-50'
            }`}
          >
            {t.label} {counts[t.value] > 0 && <span className="opacity-70">({counts[t.value]})</span>}
          </button>
        ))}
      </div>

      {/* Min score filter */}
      <div className="flex items-center gap-3 mb-5 text-sm text-gray-600">
        <span className="shrink-0">Min score: <strong>{minScore}%</strong></span>
        <input type="range" min={0} max={90} step={5} value={minScore}
          onChange={e => setMinScore(Number(e.target.value))}
          className="flex-1 max-w-xs" />
        {minScore > 0 && (
          <button onClick={() => setMinScore(0)} className="text-xs text-gray-400 hover:text-gray-600">Reset</button>
        )}
      </div>

      {loading ? (
        <p className="text-gray-400 py-12 text-center">Loading…</p>
      ) : filtered.length === 0 ? (
        <p className="text-gray-400 py-12 text-center">
          {matches.length === 0
            ? 'No matches yet — they appear after the next sync cycle (every 30 min).'
            : 'No matches for this filter.'}
        </p>
      ) : (
        <div className="space-y-3">
          {filtered.map(m => (
            <MatchCard key={m.id} m={m} isPro={isPro} onStatusChange={updateStatus} />
          ))}
        </div>
      )}
    </div>
  )
}
