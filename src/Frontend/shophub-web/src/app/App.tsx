import {
  Button,
  Container,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

export default function App() {
  return (
    <Container maxWidth="md" sx={{ py: 8 }}>
      <Paper variant="outlined" sx={{ p: 4 }}>
        <Stack spacing={3}>
          <Typography variant="h1">
            ShopHub
          </Typography>

          <Typography color="text.secondary">
            Discover your next favorite.
          </Typography>

          <Button variant="contained">
            Browse products
          </Button>
        </Stack>
      </Paper>
    </Container>
  )
}