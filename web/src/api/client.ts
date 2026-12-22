/**
 * API çağrıları için ince bir fetch sarmalayıcısı. Hata durumunda backend'in döndüğü
 * yerelleştirilmiş mesajı taşıyan bir ApiError fırlatır.
 */

export class ApiError extends Error {
  readonly status: number
  readonly errorCode: string | null
  readonly alanHatalari: Record<string, string[]>

  constructor(status: number, message: string, errorCode: string | null, alanHatalari: Record<string, string[]>) {
    super(message)
    this.status = status
    this.errorCode = errorCode
    this.alanHatalari = alanHatalari
  }
}

const ortakBasliklar = { 'Accept-Language': 'tr' }

async function hataOlustur(res: Response): Promise<ApiError> {
  let govde: Record<string, unknown> = {}
  try {
    govde = await res.json()
  } catch {
    // gövde JSON değil
  }
  // Uygulamanın hata formatı: { errorCode, message, errors: [{ field, message }] }
  // ASP.NET model doğrulama formatı (ProblemDetails): { title, errors: { alan: [mesaj] } }
  let alanHatalari: Record<string, string[]> = {}
  if (Array.isArray(govde.errors))
    for (const { field, message } of govde.errors as { field: string; message: string }[])
      (alanHatalari[field] ??= []).push(message)
  else alanHatalari = (govde.errors as Record<string, string[]> | null) ?? {}
  // Alan hatası varsa genel "doğrulama hatası" mesajından daha açıklayıcıdır.
  const [ilkAlan, ilkMesajlar] = Object.entries(alanHatalari)[0] ?? []
  const ilkAlanHatasi = ilkMesajlar && (ilkAlan?.startsWith('Satır') ? `${ilkAlan}: ${ilkMesajlar[0]}` : ilkMesajlar[0])
  const mesaj =
    ilkAlanHatasi ??
    (govde.message as string | undefined) ??
    (govde.title as string | undefined) ??
    `İstek başarısız oldu (HTTP ${res.status}).`
  return new ApiError(res.status, mesaj, (govde.errorCode as string | undefined) ?? null, alanHatalari)
}

export async function api<T>(yol: string, secenekler: { method?: string; body?: unknown } = {}): Promise<T> {
  // FormData'nın Content-Type'ını (boundary ile) tarayıcı kendisi yazar.
  const dosyali = secenekler.body instanceof FormData
  const res = await fetch(`/api${yol}`, {
    method: secenekler.method ?? 'GET',
    headers: {
      ...ortakBasliklar,
      ...(secenekler.body !== undefined && !dosyali ? { 'Content-Type': 'application/json' } : {}),
    },
    body: dosyali ? (secenekler.body as FormData) : secenekler.body !== undefined ? JSON.stringify(secenekler.body) : undefined,
  })

  if (!res.ok) throw await hataOlustur(res)
  if (res.status === 204) return undefined as T
  return (await res.json()) as T
}

/** Sunucunun ürettiği dosyayı indirir (dosya adını Content-Disposition başlığından alır). */
export async function dosyaIndir(yol: string, varsayilanAd: string): Promise<void> {
  const res = await fetch(`/api${yol}`, { headers: ortakBasliklar })
  if (!res.ok) throw await hataOlustur(res)

  const disposition = res.headers.get('Content-Disposition') ?? ''
  const utf8Ad = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1]
  const duzAd = /filename="?([^";]+)"?/i.exec(disposition)?.[1]
  const dosyaAdi = utf8Ad ? decodeURIComponent(utf8Ad) : (duzAd ?? varsayilanAd)

  const url = URL.createObjectURL(await res.blob())
  const a = document.createElement('a')
  a.href = url
  a.download = dosyaAdi
  a.click()
  URL.revokeObjectURL(url)
}
