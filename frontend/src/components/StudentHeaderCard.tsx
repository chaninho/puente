import { BookOpen, GraduationCap, MapPin } from 'lucide-react'
import type { ReactNode } from 'react'
import type { NamedItem, Reputation } from '@/lib/types'
import { Badge, Card, RatingStars } from '@/components/ui'
import { ProfilePhoto } from '@/components/domain'

export function StudentHeaderCard({
  photoFileId,
  name,
  displayName,
  badges,
  career,
  institution,
  commune,
  reputation,
  categories,
  languages,
  photoAction,
  onPhotoClick,
}: {
  photoFileId: string | null
  name: string
  displayName: string
  badges?: ReactNode
  career: string
  institution: string
  commune: string | null
  reputation: Reputation
  categories: NamedItem[]
  languages: NamedItem[]
  photoAction?: ReactNode
  onPhotoClick?: () => void
}) {
  return (
    <Card className="p-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start">
        <div className="relative shrink-0">
          <ProfilePhoto
            fileId={photoFileId}
            name={name}
            size="xl"
            onClick={onPhotoClick}
          />
          {photoAction}
        </div>
        <div className="flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="font-display text-2xl font-semibold text-ink">{displayName}</h2>
            {badges}
          </div>
          <div className="mt-3 space-y-2 text-sm text-muted">
            <p className="flex items-start gap-2">
              <GraduationCap className="mt-0.5 h-4 w-4 shrink-0" />
              <span>
                {career} · {institution}
              </span>
            </p>
            <p className="flex items-start gap-2">
              <MapPin className="mt-0.5 h-4 w-4 shrink-0" />
              <span>{commune ?? 'Comuna no indicada'}</span>
            </p>
          </div>
          <div className="mt-4 flex flex-wrap items-center gap-3">
            <RatingStars value={reputation.average} />
            <span className="text-xs text-muted">
              {reputation.count} {reputation.count === 1 ? 'evaluación' : 'evaluaciones'}
            </span>
          </div>
        </div>
      </div>

      <div className="mt-6 grid gap-5 sm:grid-cols-2">
        <div>
          <h3 className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Habilidades</h3>
          <div className="mt-2 flex flex-wrap gap-1.5">
            {categories.length ? (
              categories.map((category) => (
                <Badge key={category.id} tone="neutral">
                  {category.name}
                </Badge>
              ))
            ) : (
              <p className="text-sm text-muted">Sin habilidades declaradas.</p>
            )}
          </div>
        </div>
        <div>
          <h3 className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Idiomas</h3>
          <div className="mt-2 flex flex-wrap gap-1.5">
            {languages.length ? (
              languages.map((language) => (
                <Badge key={language.id} tone="info">
                  <BookOpen className="h-3.5 w-3.5" /> {language.name}
                </Badge>
              ))
            ) : (
              <p className="text-sm text-muted">Sin idiomas declarados.</p>
            )}
          </div>
        </div>
      </div>
    </Card>
  )
}
