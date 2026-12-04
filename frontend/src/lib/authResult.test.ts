import { describe, expect, it } from 'vitest'
import {
  isEmailVerificationChallenge,
  type AuthResponse,
  type EmailVerificationChallenge,
} from './types'

const challenge: EmailVerificationChallenge = {
  requiresEmailVerification: true,
  email: 'estudiante@udec.cl',
  expiresInSeconds: 600,
  resendCooldownSeconds: 60,
}

const session: AuthResponse = {
  accessToken: 'access',
  refreshToken: 'refresh',
  expiresInSeconds: 900,
  user: {
    id: '1',
    email: 'estudiante@udec.cl',
    phone: null,
    firstName: 'Camila',
    lastName: 'Rojas',
    fullName: 'Camila Rojas',
    role: 'Estudiante',
    status: 'Activa',
    isFlagged: false,
    hasStudentProfile: true,
    hasEmployerProfile: false,
    employerType: null,
    employerDisplayName: null,
    suspensionMessage: null,
    emailConfirmed: true,
  },
}

describe('isEmailVerificationChallenge', () => {
  it('detects the verification challenge response', () => {
    expect(isEmailVerificationChallenge(challenge)).toBe(true)
  })

  it('rejects a normal session response', () => {
    expect(isEmailVerificationChallenge(session)).toBe(false)
  })
})
