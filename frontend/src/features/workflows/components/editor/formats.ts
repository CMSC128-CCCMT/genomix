// File format helpers. Always keep lists in increasing alphabetical order.

export const PRESET_FORMATS = [
  'bam', 'cfasta', 'csv', 'fasta', 'fasta.bz2', 'fasta.gz', 'fastq', 'fastq.gz',
  'gff', 'html', 'json', 'tsv', 'txt', 'vcf',
].sort((a, b) => a.localeCompare(b))

export const sortFormats = (f: string[]) => [...f].sort((a, b) => a.localeCompare(b))

export const describeFormat = (f: string) => `This is ${f}`

/** Returns a clean extension ("fasta.gz") or null if the input is not valid. */
export function normalizeFormat(raw: string): string | null {
  const v = raw.trim().toLowerCase().replace(/^\.+/, '')
  return /^[a-z0-9]+(\.[a-z0-9]+)*$/.test(v) ? v : null
}

/** Empty list = anything is accepted. */
export function fileMatchesFormats(fileName: string, formats: string[]): boolean {
  if (formats.length === 0) return true
  const n = fileName.toLowerCase()
  return formats.some((f) => n.endsWith('.' + f))
}

/** Compatible if either side accepts anything, or they share at least one format. */
export function formatsCompatible(provided: string[], accepted: string[]): boolean {
  if (provided.length === 0 || accepted.length === 0) return true
  return provided.some((f) => accepted.includes(f))
}

export const formatList = (f: string[]) => (f.length ? sortFormats(f).join(', ') : 'any')