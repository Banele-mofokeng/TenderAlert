import { useEffect, useState } from 'react'
import { getTenders, getTender, triggerSync, TenderSummary, TenderDetail } from '../api/client'
import { useAppStore } from '../store/useAppStore'

const PROVINCES = ['', 'Gauteng', 'Western Cape', 'KwaZulu-Natal', 'Eastern Cape', 'Free State', 'Limpopo', 'Mpumalanga', 'North West', 'Northern Cape', 'National']

function daysLeft(endDate: string | null): string {
  if (!endDate) return 'No deadline'
  const days = Math.ceil((new Date(endDate).getTime() - Date.now()) / 86400000)
  if (days < 0) return 'Closed'
  if (days === 0) return 'Closes today!'
  return `${days} day${days === 1 ? '' : 's'} left`
}

function fmt(date: string | null | undefined) {
  return date ? new Date(date).toLocaleDateString('en-ZA', { day: 'numeric', month: 'short', year: 'numeric' }) : null
}

function fmtMoney(value: number | null | undefined, currency: string | null | undefined) {
  if (!value) return null
  return `${currency ?? 'ZAR'} ${value.toLocaleString('en-ZA')}`
}

function DetailRow({ label, value }: { label: string; value: string | null | undefined }) {
  if (!value) return null
  return (
    <div className="grid grid-cols-[140px_1fr] gap-2 text-sm py-1 border-b border-gray-50">
      <span className="text-gray-400 font-medium">{label}</span>
      <span className="text-gray-800">{value}</span>
    </div>
  )
}

function TenderCard({ tender }: { tender: TenderSummary }) {
  const [expanded, setExpanded] = useState(false)
  const [detail, setDetail] = useState<TenderDetail | null>(null)
  const [loadingDetail, setLoadingDetail] = useState(false)

  const toggle = async () => {
    if (!expanded && !detail) {
      setLoadingDetail(true)
      try {
        const d = await getTender(tender.id)
        setDetail(d)
      } finally {
        setLoadingDetail(false)
      }
    }
    setExpanded(e => !e)
  }

  const dl = daysLeft(tender.tenderPeriodEnd)
  const isUrgent = dl.includes('today') || dl.includes('1 day')

  return (
    <div className="bg-white border rounded-xl overflow-hidden hover:shadow-sm transition">
      {/* Summary row — always visible */}
      <button
        onClick={toggle}
        className="w-full text-left p-4 focus:outline-none"
      >
        <div className="flex justify-between gap-4">
          <div className="flex-1 min-w-0">
            <p className="text-xs text-gray-400 font-mono mb-0.5">{tender.ocid}</p>
            <h3 className="font-semibold text-gray-800 leading-snug">{tender.title}</h3>
            <p className="text-sm text-gray-500 mt-1">
              {tender.procuringEntityName ?? tender.ocid}
              {tender.province ? ` · ${tender.province}` : ' · National'}
              {tender.estimatedValue ? ` · R${tender.estimatedValue.toLocaleString('en-ZA')}` : ''}
            </p>
            <div className="flex flex-wrap gap-2 mt-2">
              {tender.category && (
                <span className="text-xs bg-gray-100 text-gray-600 px-2 py-0.5 rounded-full">{tender.category}</span>
              )}
              {tender.hasBriefingSession && (
                <span className={`text-xs px-2 py-0.5 rounded-full ${tender.briefingCompulsory ? 'bg-red-50 text-red-700' : 'bg-amber-50 text-amber-700'}`}>
                  📋 Briefing{tender.briefingCompulsory ? ' (COMPULSORY)' : ''}
                  {tender.briefingDate ? ` — ${fmt(tender.briefingDate)}` : ''}
                </span>
              )}
            </div>
          </div>
          <div className="flex flex-col items-end gap-2 shrink-0">
            <span className={`text-xs font-medium px-2 py-1 rounded-full ${isUrgent ? 'bg-red-100 text-red-700' : 'bg-brand-50 text-brand-700'}`}>
              {dl}
            </span>
            <span className="text-xs text-gray-400">{expanded ? '▲ Less' : '▼ More'}</span>
          </div>
        </div>
      </button>

      {/* Expanded detail panel */}
      {expanded && (
        <div className="border-t bg-gray-50 px-4 py-4">
          {loadingDetail ? (
            <p className="text-sm text-gray-400 py-4 text-center">Loading details…</p>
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
              <DetailRow label="Estimated value" value={fmtMoney(detail.estimatedValue, detail.currency)} />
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
              <DetailRow label="First seen" value={fmt(detail.firstSeenUtc)} />
              {detail.documentsJson && (() => {
                try {
                  const docs: { url?: string; title?: string }[] = JSON.parse(detail.documentsJson!)
                  return docs.length > 0 ? (
                    <div className="pt-2">
                      <p className="text-xs text-gray-400 font-medium mb-1">Documents</p>
                      <ul className="space-y-1">
                        {docs.map((d, i) => (
                          <li key={i}>
                            {d.url
                              ? <a href={d.url} target="_blank" rel="noopener noreferrer" className="text-sm text-blue-600 hover:underline">{d.title ?? d.url}</a>
                              : <span className="text-sm text-gray-600">{d.title}</span>
                            }
                          </li>
                        ))}
                      </ul>
                    </div>
                  ) : null
                } catch { return null }
              })()}
            </div>
          ) : null}
        </div>
      )}
    </div>
  )
}

export default function TenderFeed() {
  const [tenders, setTenders] = useState<TenderSummary[]>([])
  const [total, setTotal] = useState(0)
  const [search, setSearch] = useState('')
  const [province, setProvince] = useState('')
  const [page, setPage] = useState(1)
  const [loading, setLoading] = useState(false)
  const [syncing, setSyncing] = useState(false)

  const load = async () => {
    setLoading(true)
    try {
      const data = await getTenders({ search: search || undefined, province: province || undefined, page })
      setTenders(data.items)
      setTotal(data.total)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [page, province]) // eslint-disable-line react-hooks/exhaustive-deps

  const isAdmin = useAppStore(s => s.user?.role === 'Admin')

  const handleSync = async () => {
    setSyncing(true)
    try {
      await triggerSync()
      await load()
    } finally {
      setSyncing(false)
    }
  }

  return (
    <div>
      <div className="flex flex-wrap items-center gap-3 mb-4">
        <input
          className="flex-1 min-w-48 border rounded-lg px-3 py-2 text-sm"
          placeholder="Search tenders…"
          value={search}
          onChange={e => setSearch(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && (setPage(1), load())}
        />
        <select
          className="border rounded-lg px-3 py-2 text-sm bg-white"
          value={province}
          onChange={e => { setProvince(e.target.value); setPage(1) }}
        >
          {PROVINCES.map(p => <option key={p} value={p}>{p || 'All provinces'}</option>)}
        </select>
        {isAdmin && (
          <button
            onClick={handleSync}
            disabled={syncing}
            className="bg-brand-700 text-white text-sm px-4 py-2 rounded-lg hover:bg-brand-900 disabled:opacity-50"
          >
            {syncing ? 'Syncing…' : 'Sync now'}
          </button>
        )}
      </div>

      <p className="text-sm text-gray-500 mb-3">{total} open tenders</p>

      {loading ? (
        <p className="text-gray-400 py-12 text-center">Loading…</p>
      ) : (
        <div className="space-y-3">
          {tenders.map(t => <TenderCard key={t.id} tender={t} />)}
          {tenders.length === 0 && (
            <p className="text-gray-400 py-12 text-center">
              No tenders yet — hit "Sync now" to pull from the eTenders API.
            </p>
          )}
        </div>
      )}

      <div className="flex justify-center gap-2 mt-6">
        <button onClick={() => setPage(p => Math.max(1, p - 1))} disabled={page === 1}
          className="px-3 py-1 border rounded text-sm disabled:opacity-40">Prev</button>
        <span className="px-3 py-1 text-sm text-gray-500">Page {page}</span>
        <button onClick={() => setPage(p => p + 1)} disabled={tenders.length < 20}
          className="px-3 py-1 border rounded text-sm disabled:opacity-40">Next</button>
      </div>
    </div>
  )
}
