import { useState } from 'react'
import { Box } from '@mui/material'

import Inventory2OutlinedIcon
  from '@mui/icons-material/Inventory2Outlined'

interface ProductImageProps {
  imageUrl: string | null
  name: string
  height?: number
}

function resolveImageUrl(
  value: string | null,
): string | undefined {
  if (!value) return undefined

  try {
    const url = new URL(value)

    if (
      url.protocol === 'http:' ||
      url.protocol === 'https:'
    ) {
      return url.href
    }
  } catch {
    return undefined
  }

  return undefined
}

export function ProductImage({
  imageUrl,
  name,
  height = 220,
}: ProductImageProps) {
  const [failedUrl, setFailedUrl] =
    useState<string | null>(null)

  const safeUrl = resolveImageUrl(imageUrl)

  const showImage =
    safeUrl && failedUrl !== safeUrl

  return (
    <Box
      sx={{
        height,
        bgcolor: '#f1f5f9',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        overflow: 'hidden',
      }}
    >
      {showImage ? (
        <Box
          component="img"
          src={safeUrl}
          alt={name}
          loading="lazy"
          referrerPolicy="no-referrer"
          onError={() => setFailedUrl(safeUrl)}
          sx={{
            width: '100%',
            height: '100%',
            objectFit: 'contain',
          }}
        />
      ) : (
        <Inventory2OutlinedIcon
          aria-label="Product image unavailable"
          sx={{
            fontSize: 64,
            color: '#94a3b8',
          }}
        />
      )}
    </Box>
  )
}