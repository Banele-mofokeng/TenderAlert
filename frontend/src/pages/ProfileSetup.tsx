import { useEffect, useState } from 'react'
import { getProfiles, saveProfile, SmmeProfile } from '../api/client'
import { useAppStore } from '../store/useAppStore'

const EMPTY: SmmeProfile = {
  companyName: '',
  registrationNumber: null,
  csdNumber: null,
  cidbGrading: null,
  bbbeeLevel: null,
  capabilityStatement: '',
  keywords: '',
  provinces: '',
  minContractValue: null,
  maxContractValue: null,
  whatsAppNumber: '',
  email: null,
  alertThreshold: 65,
}

export default function ProfileSetup() {
  const { profile, setProfile } = useAppStore()
  const [form, setForm] = useState<SmmeProfile>(profile ?? EMPTY)
  const [saving, setSaving] = useState(false)
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    getProfiles().then(list => {
      if (list.length > 0) {
        setProfile(list[0])
        setForm(list[0])
      }
    }).catch(() => {})
  }, []) // eslint-disable-line react-hooks/exhaustive-deps

  const set = (key: keyof SmmeProfile, value: string | number | null) =>
    setForm(f => ({ ...f, [key]: value }))

  const handleSave = async () => {
    setSaving(true)
    setSaved(false)
    try {
      const result = await saveProfile(form)
      setProfile(result)
      setForm(result)
      setSaved(true)
    } finally {
      setSaving(false)
    }
  }

  const input = 'w-full border border-ink/20 rounded-lg px-3 py-2 text-sm bg-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink'
  const label = 'block font-mono text-[11px] uppercase tracking-[0.12em] text-muted mb-1'

  return (
    <div className="max-w-2xl">
      <p className="font-mono text-[11px] uppercase tracking-[0.22em] text-muted">The intake</p>
      <h2 className="font-display text-2xl font-bold tracking-tight text-ink mb-1">Company profile</h2>
      <p className="text-sm text-ink/60 mb-6">
        This profile drives the matching — the more detail, the sharper your matches.
      </p>

      <div className="bg-white border border-ink/15 rounded-xl p-5 space-y-4">
        <div className="grid sm:grid-cols-2 gap-4">
          <div>
            <label className={label}>Company name *</label>
            <input className={input} value={form.companyName} onChange={e => set('companyName', e.target.value)} />
          </div>
          <div>
            <label className={label}>WhatsApp number * (e.g. 27821234567)</label>
            <input className={input} value={form.whatsAppNumber} onChange={e => set('whatsAppNumber', e.target.value)} />
          </div>
          <div>
            <label className={label}>CIPC registration number</label>
            <input className={input} value={form.registrationNumber ?? ''} onChange={e => set('registrationNumber', e.target.value || null)} />
          </div>
          <div>
            <label className={label}>CSD number (MAAA…)</label>
            <input className={input} value={form.csdNumber ?? ''} onChange={e => set('csdNumber', e.target.value || null)} />
          </div>
          <div>
            <label className={label}>CIDB grading (e.g. 3CE)</label>
            <input className={input} value={form.cidbGrading ?? ''} onChange={e => set('cidbGrading', e.target.value || null)} />
          </div>
          <div>
            <label className={label}>B-BBEE level</label>
            <input className={input} value={form.bbbeeLevel ?? ''} onChange={e => set('bbbeeLevel', e.target.value || null)} />
          </div>
        </div>

        <div>
          <label className={label}>What does your company do? *</label>
          <textarea
            className={input} rows={4}
            placeholder="E.g. We are a Level 1 B-BBEE civil construction company specialising in road maintenance, stormwater drainage and sidewalk paving for municipal clients…"
            value={form.capabilityStatement}
            onChange={e => set('capabilityStatement', e.target.value)}
          />
        </div>

        <div className="grid sm:grid-cols-2 gap-4">
          <div>
            <label className={label}>Keywords (comma separated)</label>
            <input className={input} placeholder="construction, plumbing, civil works"
              value={form.keywords} onChange={e => set('keywords', e.target.value)} />
          </div>
          <div>
            <label className={label}>Provinces you service (comma separated)</label>
            <input className={input} placeholder="Gauteng, Free State"
              value={form.provinces} onChange={e => set('provinces', e.target.value)} />
          </div>
          <div>
            <label className={label}>Min contract value (R)</label>
            <input className={input} type="number" value={form.minContractValue ?? ''}
              onChange={e => set('minContractValue', e.target.value ? Number(e.target.value) : null)} />
          </div>
          <div>
            <label className={label}>Max contract value (R)</label>
            <input className={input} type="number" value={form.maxContractValue ?? ''}
              onChange={e => set('maxContractValue', e.target.value ? Number(e.target.value) : null)} />
          </div>
        </div>

        <div>
          <label className={label}>Alert threshold — {form.alertThreshold}% match or better</label>
          <input type="range" min={40} max={95} step={5} className="w-full accent-signal"
            value={form.alertThreshold}
            onChange={e => set('alertThreshold', Number(e.target.value))} />
        </div>

        <div className="flex items-center gap-3 pt-2">
          <button
            onClick={handleSave}
            disabled={saving || !form.companyName || !form.whatsAppNumber || !form.capabilityStatement}
            className="bg-signal text-white px-5 py-2 rounded-lg text-sm font-semibold hover:brightness-95 disabled:opacity-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-ink"
          >
            {saving ? 'Saving…' : 'Save profile'}
          </button>
          {saved && <span className="font-mono text-[11px] uppercase tracking-[0.12em] text-signal">✓ saved — alerts are live</span>}
        </div>
      </div>
    </div>
  )
}
