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

  const input = 'w-full border rounded-lg px-3 py-2 text-sm'
  const label = 'block text-sm font-medium text-gray-700 mb-1'

  return (
    <div className="max-w-2xl">
      <h2 className="text-xl font-bold text-gray-800 mb-1">Company Profile</h2>
      <p className="text-sm text-gray-500 mb-6">
        This profile drives the AI matching — the more detail, the better the matches.
      </p>

      <div className="bg-white border rounded-xl p-5 space-y-4">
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
          <label className={label}>Alert threshold: {form.alertThreshold}% match or better</label>
          <input type="range" min={40} max={95} step={5} className="w-full"
            value={form.alertThreshold}
            onChange={e => set('alertThreshold', Number(e.target.value))} />
        </div>

        <div className="flex items-center gap-3 pt-2">
          <button
            onClick={handleSave}
            disabled={saving || !form.companyName || !form.whatsAppNumber || !form.capabilityStatement}
            className="bg-brand-700 text-white px-5 py-2 rounded-lg text-sm font-medium hover:bg-brand-900 disabled:opacity-50"
          >
            {saving ? 'Saving…' : 'Save profile'}
          </button>
          {saved && <span className="text-sm text-green-600">✓ Saved — alerts are live</span>}
        </div>
      </div>
    </div>
  )
}
