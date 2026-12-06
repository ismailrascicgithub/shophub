import {
  Box,
  Card,
  CardContent,
  Skeleton,
  Stack,
} from '@mui/material'

export function ProductGridSkeleton() {
  return (
    <Box
      aria-label="Loading products"
      role="status"
      sx={{
        display: 'grid',
        gap: 3,

        gridTemplateColumns: {
          xs: '1fr',
          sm: 'repeat(2, minmax(0, 1fr))',
          md: 'repeat(3, minmax(0, 1fr))',
          lg: 'repeat(4, minmax(0, 1fr))',
        },
      }}
    >
      {Array.from({ length: 8 }, (_, index) => (
        <Card key={index}>
          <Skeleton
            variant="rectangular"
            height={220}
          />

          <CardContent>
            <Stack spacing={1}>
              <Skeleton width="40%" />
              <Skeleton width="90%" />
              <Skeleton width="35%" />
              <Skeleton height={40} />
            </Stack>
          </CardContent>
        </Card>
      ))}
    </Box>
  )
}