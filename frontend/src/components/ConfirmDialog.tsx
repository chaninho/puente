import { useCallback, useState } from 'react'
import { Button, Modal } from '@/components/ui'

interface ConfirmOptions {
  title: string
  description: string
  confirmLabel?: string
  cancelLabel?: string
  tone?: 'primary' | 'danger'
  onConfirm: () => void
}

export function useConfirmDialog() {
  const [options, setOptions] = useState<ConfirmOptions | null>(null)

  const confirm = useCallback((next: ConfirmOptions) => setOptions(next), [])

  const dialog = (
    <Modal
      open={Boolean(options)}
      onOpenChange={(open) => {
        if (!open) setOptions(null)
      }}
      title={options?.title ?? ''}
      description={options?.description}
      footer={
        <>
          <Button variant="outline" onClick={() => setOptions(null)}>
            {options?.cancelLabel ?? 'Cancelar'}
          </Button>
          <Button
            variant={options?.tone === 'danger' ? 'danger' : 'primary'}
            onClick={() => {
              const action = options?.onConfirm
              setOptions(null)
              action?.()
            }}
          >
            {options?.confirmLabel ?? 'Confirmar'}
          </Button>
        </>
      }
    />
  )

  return { confirm, dialog }
}
