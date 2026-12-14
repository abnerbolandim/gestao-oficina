export const mailUrl = process.env.MAIL_URL ?? 'http://localhost:8025'

export const sessions = {
  Atendente: 'e2e/.sessions/atendente.json',
  Mecânico: 'e2e/.sessions/mecanico.json',
}

export function cpf(): string {
  const digits = Array.from({ length: 9 }, () => Math.floor(Math.random() * 10))
  const check = (numbers: number[]) => {
    const sum = numbers.reduce((total, digit, i) => total + digit * (numbers.length + 1 - i), 0) % 11
    return sum < 2 ? 0 : 11 - sum
  }
  digits.push(check(digits))
  digits.push(check(digits))
  return digits.join('')
}

export function plate(): string {
  const letter = () => String.fromCharCode(65 + Math.floor(Math.random() * 26))
  const digit = () => String(Math.floor(Math.random() * 10))
  return letter() + letter() + letter() + digit() + letter() + digit() + digit()
}
