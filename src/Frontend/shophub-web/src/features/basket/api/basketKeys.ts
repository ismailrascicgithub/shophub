export const basketKeys = {
  all: ['basket'] as const,

  current: (userId: string) =>
    [...basketKeys.all, userId] as const,
}