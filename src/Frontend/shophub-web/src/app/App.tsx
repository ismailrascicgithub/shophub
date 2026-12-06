import { useState } from 'react'

import {
  Alert,
  Button,
  Container,
  Stack,
  Typography,
} from '@mui/material'

import { apiClient } from '../api/apiClient'
import { useAuth } from '../auth/useAuth'

export default function App() {
  const auth = useAuth()

  const [result, setResult] = useState('')
  const [error, setError] = useState('')

  async function testRequest(path: string) {
    setResult('')
    setError('')

    try {
      const response = await apiClient.get(path, {
        authentication:
          path === '/api/products'
            ? 'none'
            : 'required',
      })

      setResult(JSON.stringify(response, null, 2))
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Request failed.',
      )
    }
  }

  return (
    <Container sx={{ py: 5 }}>
      <Stack spacing={2}>
        <Typography variant="h2">
          API Client Test
        </Typography>

        <Button
          onClick={() => void auth.login()}
          disabled={!auth.isInitialized}
        >
          Sign in
        </Button>

        <Button
          onClick={() => void testRequest('/api/products')}
        >
          Test public catalog
        </Button>

        <Button
          onClick={() => void testRequest('/api/identity/me')}
        >
          Test authenticated profile
        </Button>

        {error && (
          <Alert severity="error">{error}</Alert>
        )}

        {result && (
          <pre style={{ whiteSpace: 'pre-wrap' }}>
            {result}
          </pre>
        )}
      </Stack>
    </Container>
  )
}