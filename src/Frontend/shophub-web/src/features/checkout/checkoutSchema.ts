import { z } from 'zod'

export const checkoutSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, 'Enter your full name.')
    .max(100, 'Full name is too long.'),

  addressLine: z
    .string()
    .trim()
    .min(3, 'Enter your street address.')
    .max(150, 'Address is too long.'),

  city: z
    .string()
    .trim()
    .min(2, 'Enter your city.')
    .max(80, 'City name is too long.'),

  postalCode: z
    .string()
    .trim()
    .min(2, 'Enter your postal code.')
    .max(20, 'Postal code is too long.'),

  country: z
    .string()
    .trim()
    .min(2, 'Enter your country.')
    .max(80, 'Country name is too long.'),

  phoneNumber: z
    .string()
    .trim()
    .min(7, 'Enter a valid phone number.')
    .max(30, 'Phone number is too long.')
    .regex(
      /^\+?[0-9\s().-]+$/,
      'Enter a valid phone number.',
    ),

  paymentOutcome: z.enum([
    'success',
    'failure',
  ]),
})

export type CheckoutFormValues =
  z.infer<typeof checkoutSchema>