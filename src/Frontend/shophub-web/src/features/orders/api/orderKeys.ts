export const orderKeys = {
  all: ['orders'] as const,

  user: (userId: string) =>
    [...orderKeys.all, userId] as const,

  list: (userId: string) =>
    [...orderKeys.user(userId), 'list'] as const,

  details: (
    userId: string,
    orderId: string,
  ) =>
    [
      ...orderKeys.user(userId),
      'details',
      orderId,
    ] as const,
}