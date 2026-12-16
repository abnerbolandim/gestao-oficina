import { useId, useState, type FormEvent } from 'react'

type Control = HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement

function isControl(element: Element): element is Control {
  return (
    element instanceof HTMLInputElement ||
    element instanceof HTMLTextAreaElement ||
    element instanceof HTMLSelectElement
  )
}

function decimal(value: string) {
  return value.replace('.', ',')
}

export function messageFor(control: Control) {
  const validity = control.validity
  const input = control as HTMLInputElement
  if (validity.valueMissing) return 'Preencha este campo.'
  if (validity.badInput) return 'Digite um número válido.'
  if (validity.typeMismatch) return input.type === 'email' ? 'Digite um e-mail válido.' : 'Confira este campo.'
  if (validity.tooShort) return `Use pelo menos ${input.minLength} caracteres.`
  if (validity.rangeUnderflow) {
    return input.type === 'date' ? 'Escolha hoje ou um dia depois.' : `O mínimo é ${decimal(input.min)}.`
  }
  if (validity.rangeOverflow) {
    return input.type === 'date'
      ? `Escolha um dia até ${input.max.split('-').reverse().join('/')}.`
      : `O máximo é ${decimal(input.max)}.`
  }
  if (validity.patternMismatch) return input.title || 'Confira este campo.'
  if (validity.stepMismatch) return input.step === '1' ? 'Use um número inteiro.' : 'Use no máximo 2 casas decimais.'
  return 'Confira este campo.'
}

export function useFormErrors(onValid: (event: FormEvent<HTMLFormElement>) => void) {
  const prefix = useId()
  const [errors, setErrors] = useState<Record<string, string>>({})

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const found: Record<string, string> = {}
    let first: Control | null = null
    for (const element of Array.from(event.currentTarget.elements)) {
      if (!isControl(element) || !element.name || element.validity.valid) continue
      found[element.name] ??= messageFor(element)
      first ??= element
    }
    setErrors(found)
    if (first) {
      first.focus()
      return
    }
    onValid(event)
  }

  function onChange(event: FormEvent<HTMLFormElement>) {
    const target = event.target
    if (!(target instanceof Element) || !isControl(target) || !errors[target.name]) return
    setErrors((current) => {
      const next = { ...current }
      delete next[target.name]
      return next
    })
  }

  function field(name: string) {
    const invalid = Boolean(errors[name])
    return {
      name,
      'aria-invalid': invalid || undefined,
      'aria-describedby': invalid ? `${prefix}${name}` : undefined,
    }
  }

  function error(name: string) {
    const message = errors[name]
    if (!message) return null
    return (
      <span id={`${prefix}${name}`} className="field-error" aria-hidden="true">
        {message}
      </span>
    )
  }

  return { form: { noValidate: true, onSubmit, onChange }, field, error }
}
