import {
  Box,
  Container,
  Stack,
  Typography,
} from '@mui/material'

export function Footer() {
  return (
    <Box
      component="footer"
      sx={{
        py: 3,
        bgcolor: 'background.paper',
        borderTop: 1,
        borderColor: 'divider',
      }}
    >
      <Container maxWidth="xl">
        <Stack
          direction={{ xs: 'column', sm: 'row' }}
          spacing={1}
          sx={{
            justifyContent: 'space-between',
          }}
        >
          <Typography
            variant="body2"
            sx={{ fontWeight: 600 }}
          >
            ShopHub
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            © {new Date().getFullYear()} ShopHub
          </Typography>
        </Stack>
      </Container>
    </Box>
  )
}