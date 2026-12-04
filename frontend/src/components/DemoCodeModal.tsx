import { Copy } from 'lucide-react'
import { toast } from 'sonner'
import { Button, Modal } from '@/components/ui'

const DEMO_MESSAGE =
  'La integración con el proveedor SendGrid está implementada para el envío de correos y validación de correo institucional pero debido a que este es un prototipo no se ha contratado un plan para el servicio.'

export function DemoCodeModal({
  open,
  onOpenChange,
  code,
  onUseCode,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  code: string | null
  onUseCode?: (code: string) => void
}) {
  const copyCode = async () => {
    if (!code) return

    try {
      await navigator.clipboard.writeText(code)
      toast.success('Código copiado.')
    } catch {
      toast.error('No pudimos copiar el código.')
    }
  }

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Modo demostración"
      description={DEMO_MESSAGE}
      footer={
        <>
          <Button type="button" variant="outline" onClick={copyCode}>
            <Copy className="h-4 w-4" /> Copiar
          </Button>
          {onUseCode ? (
            <Button type="button" onClick={() => onUseCode(code ?? '')}>
              Usar este código
            </Button>
          ) : (
            <Button type="button" onClick={() => onOpenChange(false)}>
              Cerrar
            </Button>
          )}
        </>
      }
    >
      <div className="rounded-2xl border border-primary/20 bg-primary-soft/60 px-4 py-5 text-center">
        <p className="text-[11px] font-bold uppercase tracking-[0.22em] text-primary-dark">
          Tu código
        </p>
        <p className="mt-2 font-mono text-3xl font-bold tracking-[0.3em] text-ink">
          {code ?? '------'}
        </p>
      </div>
      <p className="mt-3 text-center text-xs text-muted">
        En un entorno real este código llegaría al correo electrónico asociado. 
      </p>
    </Modal>
  )
}
