import { apiClient } from '../../../api/apiClient'

import type {
  UpdateProfileRequest,
  UserProfile,
} from './profile.types'

export const profileApi = {
  getProfile(signal?: AbortSignal) {
    return apiClient.get<UserProfile>(
      '/api/identity/me',
      { signal },
    )
  },

  updateProfile(
    request: UpdateProfileRequest,
  ) {
    return apiClient.put<UserProfile>(
      '/api/identity/me',
      request,
    )
  },
}