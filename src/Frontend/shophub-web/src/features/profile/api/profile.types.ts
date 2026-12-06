export interface UserProfile {
  id: string
  userId: string
  firstName: string
  lastName: string
  email: string
  phoneNumber: string | null
  createdAt: string
  updatedAt: string
}

export interface UpdateProfileRequest {
  phoneNumber: string | null
}