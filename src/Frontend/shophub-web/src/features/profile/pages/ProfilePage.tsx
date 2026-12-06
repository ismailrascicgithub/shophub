import { useState } from 'react'

import {
  Alert,
  Box,
  Button,
  Chip,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query'

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { useAuth } from '../../../auth/useAuth'
import { ApiError } from '../../../api/ApiError'

import { profileApi } from '../api/profileApi'

import type {
  UserProfile,
} from '../api/profile.types'

import {
  profileSchema,
  type ProfileFormValues,
} from '../profileSchema'

import { LoadingState }
  from '../../../components/common/LoadingState'

import { ErrorState }
  from '../../../components/common/ErrorState'

function ProfileForm({
  profile,
  userId,
}: {
  profile: UserProfile
  userId: string
}) {
  const queryClient = useQueryClient()
  const auth = useAuth()

  const [saved, setSaved] = useState(false)

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: {
      errors,
      isDirty,
    },
  } = useForm<ProfileFormValues>({
    resolver: zodResolver(profileSchema),

    defaultValues: {
      phoneNumber: profile.phoneNumber ?? '',
    },
  })

  const mutation = useMutation({
    mutationFn: profileApi.updateProfile,

    onSuccess: (updatedProfile) => {
      queryClient.setQueryData(
        ['profile', userId],
        updatedProfile,
      )

      reset({
        phoneNumber:
          updatedProfile.phoneNumber ?? '',
      })

      setSaved(true)
    },

    onError: (error) => {
      if (error instanceof ApiError) {
        const phoneErrors =
          error.problem.errors?.phoneNumber ??
          error.problem.errors?.PhoneNumber

        if (phoneErrors?.length) {
          setError('phoneNumber', {
            type: 'server',
            message: phoneErrors.join(' '),
          })
        }
      }
    },
  })

  const onSubmit = handleSubmit((values) => {
    setSaved(false)

    mutation.mutate({
      phoneNumber:
        values.phoneNumber.trim() || null,
    })
  })

  return (
    <Paper
      component="form"
      variant="outlined"
      onSubmit={onSubmit}
      sx={{
        p: { xs: 2, md: 4 },
        maxWidth: 760,
      }}
    >
      <Stack spacing={3}>
        <Typography variant="h3">
          Personal information
        </Typography>

        {saved && !isDirty && (
          <Alert severity="success">
            Your profile has been updated.
          </Alert>
        )}

        {mutation.isError && (
          <ErrorState error={mutation.error} />
        )}

        <Box
          sx={{
            display: 'grid',
            gap: 2,

            gridTemplateColumns: {
              xs: '1fr',
              sm: '1fr 1fr',
            },
          }}
        >
          <TextField
            label="First name"
            value={profile.firstName}
            slotProps={{
              input: { readOnly: true },
            }}
          />

          <TextField
            label="Last name"
            value={profile.lastName}
            slotProps={{
              input: { readOnly: true },
            }}
          />
        </Box>

        <TextField
          label="Email"
          value={profile.email}
          slotProps={{
            input: { readOnly: true },
          }}
          helperText="Managed by your ShopHub identity account."
        />

        <TextField
          label="Phone number"
          type="tel"
          {...register('phoneNumber')}
          error={Boolean(errors.phoneNumber)}
          helperText={errors.phoneNumber?.message}
          disabled={mutation.isPending}
          slotProps={{
            inputLabel: { shrink: true },
          }}
        />

        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          sx={{ flexWrap: 'wrap' }}
        >
          {auth.user?.roles
            .filter((role) =>
              ['Customer', 'Admin'].includes(role),
            )
            .map((role) => (
              <Chip
                key={role}
                label={role}
                color="primary"
                variant="outlined"
              />
            ))}
        </Stack>

        <Button
          type="submit"
          variant="contained"
          disabled={
            !isDirty ||
            mutation.isPending
          }
          sx={{ alignSelf: 'flex-start' }}
        >
          {mutation.isPending
            ? 'Saving...'
            : 'Save changes'}
        </Button>
      </Stack>
    </Paper>
  )
}

export function ProfilePage() {
  const auth = useAuth()

  const userId = auth.user?.id ?? ''

  const profileQuery = useQuery({
    queryKey: ['profile', userId],

    queryFn: ({ signal }) =>
      profileApi.getProfile(signal),

    enabled:
      auth.isInitialized &&
      auth.isAuthenticated &&
      Boolean(userId),
  })

  if (!auth.isInitialized) {
    return (
      <LoadingState message="Checking your session..." />
    )
  }

  if (auth.error) {
    return (
      <Alert severity="error">
        {auth.error}
      </Alert>
    )
  }

  if (!auth.isAuthenticated) {
    return (
      <Alert severity="warning">
        Please sign in to access your profile.
      </Alert>
    )
  }

  if (!userId) {
    return (
      <Alert severity="error">
        User identifier is missing from the
        authentication session.
        Please sign out and sign in again.
      </Alert>
    )
  }

  if (
    profileQuery.isPending &&
    profileQuery.fetchStatus === 'paused'
  ) {
    return (
      <Alert severity="warning">
        Profile loading is paused.
        Please check your network connection.
      </Alert>
    )
  }

  if (profileQuery.isPending) {
    return (
      <LoadingState message="Loading your profile..." />
    )
  }

  if (profileQuery.isError) {
    return (
      <ErrorState
        error={profileQuery.error}
        onRetry={() => {
          void profileQuery.refetch()
        }}
      />
    )
  }

  return (
    <Stack spacing={3}>
      <Typography variant="h1">
        My profile
      </Typography>

      <ProfileForm
        key={userId}
        userId={userId}
        profile={profileQuery.data}
      />
    </Stack>
  )
}