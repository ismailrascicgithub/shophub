import { z } from 'zod'

export const profileSchema = z.object({
  phoneNumber: z
    .string()
    .trim()
    .max(30, 'Phone number is too long.')
    .refine(
      (value) =>
        value.length === 0 ||
        /^[0-9+\- ()]+$/.test(value),
      'Phone number contains invalid characters.',
    )
    .refine(
      (value) =>
        value.length === 0 ||
        value.replace(/\D/g, '').length >= 7,
      'Enter at least seven digits.',
    ),
})

export type ProfileFormValues =
  z.infer<typeof profileSchema>