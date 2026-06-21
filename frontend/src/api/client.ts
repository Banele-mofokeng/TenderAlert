import axios from 'axios'

export const TOKEN_KEY = 'ta_token'

export const api = axios.create({
  baseURL: '/api',
  headers: { 'Content-Type': 'application/json' },
})

// Attach the JWT to every request.
api.interceptors.request.use(config => {
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

// On 401 the token is missing/expired — drop it and bounce to login.
api.interceptors.response.use(
  res => res,
  err => {
    if (err.response?.status === 401) {
      localStorage.removeItem(TOKEN_KEY)
      if (location.pathname !== '/login') location.href = '/login'
    }
    return Promise.reject(err)
  },
)

// ---------- Types ----------

export interface TenderSummary {
  id: string
  ocid: string
  title: string
  province: string | null
  category: string | null
  procuringEntityName: string | null
  tenderPeriodEnd: string | null
  hasBriefingSession: boolean
  briefingCompulsory: boolean
  briefingDate: string | null
  estimatedValue: number | null
  currency: string | null
}

export interface PagedTenders {
  total: number
  page: number
  pageSize: number
  items: TenderSummary[]
}

export interface SmmeProfile {
  id?: string
  companyName: string
  registrationNumber: string | null
  csdNumber: string | null
  cidbGrading: string | null
  bbbeeLevel: string | null
  capabilityStatement: string
  keywords: string
  provinces: string
  minContractValue: number | null
  maxContractValue: number | null
  whatsAppNumber: string
  email: string | null
  alertThreshold: number
}

export interface TenderMatch {
  id: string
  score: number
  reason: string | null
  status: number
  alertSent: boolean
  createdUtc: string
  tender: {
    id: string
    title: string
    province: string | null
    procuringEntityName: string | null
    tenderPeriodEnd: string | null
    hasBriefingSession: boolean
    briefingCompulsory: boolean
  }
}

// ---------- Calls ----------

export interface TenderDetail extends TenderSummary {
  description: string | null
  mainProcurementCategory: string | null
  deliveryLocation: string | null
  eligibilityCriteria: string | null
  specialConditions: string | null
  buyerName: string | null
  status: string | null
  tenderPeriodStart: string | null
  briefingVenue: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  documentsJson: string | null
  firstSeenUtc: string
}

export const getTenders = (params: { province?: string; search?: string; page?: number }) =>
  api.get<PagedTenders>('/tenders', { params }).then(r => r.data)

export const getTender = (id: string) =>
  api.get<TenderDetail>(`/tenders/${id}`).then(r => r.data)

export const getProfiles = () =>
  api.get<SmmeProfile[]>('/profiles').then(r => r.data)

export const saveProfile = (profile: SmmeProfile) =>
  profile.id
    ? api.put<SmmeProfile>(`/profiles/${profile.id}`, profile).then(r => r.data)
    : api.post<SmmeProfile>('/profiles', profile).then(r => r.data)

export const getMatches = (profileId: string, minScore = 0) =>
  api.get<TenderMatch[]>(`/matches/profile/${profileId}`, { params: { minScore } }).then(r => r.data)

export const setMatchStatus = (matchId: string, status: number) =>
  api.patch(`/matches/${matchId}/status`, { status })

export interface BidDraft {
  draft: string | null
  draftedUtc: string | null
}

// Pro feature — backend returns 403 below Pro.
export const getBidDraft = (matchId: string) =>
  api.get<BidDraft>(`/matches/${matchId}/draft`).then(r => r.data)

export const createBidDraft = (matchId: string) =>
  api.post<BidDraft>(`/matches/${matchId}/draft`).then(r => r.data)

export const triggerSync = () => api.post('/sync/run')

// ---------- Auth ----------

export interface AuthResponse {
  token: string
  expiresUtc: string
  userId: string
  email: string
  role: string
}

export const login = (email: string, password: string) =>
  api.post<AuthResponse>('/auth/login', { email, password }).then(r => r.data)

export const register = (email: string, password: string) =>
  api.post<AuthResponse>('/auth/register', { email, password }).then(r => r.data)

// ---------- Billing ----------

export interface Plan {
  tier: string
  priceCents: number
  priceRand: number
}

export interface Subscription {
  tier: string // effective tier (Free if lapsed)
  plan: string // purchased tier
  subscriptionExpiresUtc: string | null
}

// Backend SubscriptionTier enum values.
export const TIER_VALUE: Record<string, number> = { Free: 0, Starter: 1, Pro: 2, Enterprise: 3 }

export const TIER_PERKS: Record<string, string[]> = {
  Starter: ['Unlimited tender alerts', 'AI matching with reasons', 'WhatsApp + dashboard'],
  Pro: ['Everything in Starter', 'AI bid response drafting', 'Priority matching'],
  Enterprise: ['Everything in Pro', 'Compliance pack assembly (coming soon)', 'Dedicated support'],
}

export const getPlans = () => api.get<Plan[]>('/billing/plans').then(r => r.data)

export const getSubscription = () => api.get<Subscription>('/billing/subscription').then(r => r.data)

export const checkout = (tier: number) =>
  api.post<{ authorizationUrl: string; reference: string }>('/billing/checkout', { tier }).then(r => r.data)

export const verifyPayment = (reference: string) =>
  api.get<{ applied: boolean }>('/billing/verify', { params: { reference } }).then(r => r.data)
