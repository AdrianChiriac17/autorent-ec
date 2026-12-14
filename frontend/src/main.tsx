import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router'
import { App } from './app/App'
import { AuthProvider } from './features/auth/AuthProvider'
import { MockStoreProvider } from './lib/MockStoreProvider'
import './styles/index.css'

const root = document.getElementById('root')
if (!root) {
  throw new Error('Root element #root not found')
}

createRoot(root).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider>
        <MockStoreProvider>
          <App />
        </MockStoreProvider>
      </AuthProvider>
    </BrowserRouter>
  </StrictMode>,
)
