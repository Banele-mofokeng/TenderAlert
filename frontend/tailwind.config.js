/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        // Procurement ledger palette: ink on cool bond paper, government stamp red,
        // signal emerald for the "matched" payoff state.
        paper: '#EEF1F4',
        ink: '#0F2A43',
        stamp: '#D6453D',
        signal: '#119A57',
        muted: '#5E7184',
        brand: {
          50: '#eaf1fb',
          500: '#2563eb',
          700: '#1a3c6e',
          900: '#0f2444',
        },
      },
      fontFamily: {
        display: ['"Bricolage Grotesque"', 'system-ui', 'sans-serif'],
        sans: ['Inter', 'system-ui', 'sans-serif'],
        mono: ['"IBM Plex Mono"', 'ui-monospace', 'monospace'],
      },
    },
  },
  plugins: [],
}
