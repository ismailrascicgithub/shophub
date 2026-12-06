import type { ProblemDetails } from './api.types'

export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails
  readonly correlationId?: string

  constructor(
    status: number,
    problem: ProblemDetails,
    correlationId?: string,
  ) {
    super(
      problem.detail ??
      problem.title ??
      `Request failed with status ${status}.`,
    )

    this.name = 'ApiError'
    this.status = status
    this.problem = problem
    this.correlationId = correlationId
  }
}