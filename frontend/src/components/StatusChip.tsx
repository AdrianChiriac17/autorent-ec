export type ChipTone = 'default' | 'wait' | 'paid' | 'road' | 'no'

const tones: Record<ChipTone, string> = {
  default: 'chip',
  wait: 'chip chip--wait',
  paid: 'chip chip--paid',
  road: 'chip chip--road',
  no: 'chip chip--no',
}

export function StatusChip({ tone = 'default', children }: { tone?: ChipTone; children: string }) {
  return <span className={tones[tone]}>{children}</span>
}
