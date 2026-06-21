/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        brand: {
          50: '#eaf1fb',
          500: '#2563eb',
          700: '#1a3c6e',
          900: '#0f2444',
        },
      },
    },
  },
  plugins: [],
}
