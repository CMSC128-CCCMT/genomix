import type { ToolDef } from './types'

// Dummy data. Later replace with GET /tools (same shape, ports come from the Tools table).
const FASTQ = ['fastq', 'fastq.gz']
const FASTA = ['fasta', 'fasta.gz']

export const DUMMY_TOOLS: ToolDef[] = [
  {
    toolID: 'tool-fastqc', name: 'FastQC', category: 'Quality Control', version: '0.11.9',
    description: 'Quality report for sequencing reads.',
    inputs: [{ id: 'sequenceReads', label: 'Sequence Reads', formats: FASTQ }],
    outputs: [
      { id: 'report', label: 'report', formats: ['html'] },
      { id: 'rawData', label: 'raw data', formats: ['txt'] },
    ],
  },
  {
    toolID: 'tool-multiqc', name: 'MultiQC', category: 'Quality Control', version: '1.35',
    description: 'Aggregates QC results into one report.',
    inputs: [{ id: 'qcResults', label: 'QC Results', formats: ['txt', 'html'] }],
    outputs: [{ id: 'report', label: 'report', formats: ['html'] }],
  },
  {
    toolID: 'tool-trimmomatic', name: 'Trimmomatic', category: 'Read Processing', version: '0.39',
    description: 'Trims adapters and low-quality bases.',
    inputs: [{ id: 'sequenceReads', label: 'Sequence Reads', formats: FASTQ }],
    outputs: [{ id: 'trimmed', label: 'trimmed reads', formats: ['fastq'] }],
  },
  {
    toolID: 'tool-cutadapt', name: 'Cutadapt', category: 'Read Processing', version: '4.9',
    description: 'Removes adapter sequences.',
    inputs: [{ id: 'sequenceReads', label: 'Sequence Reads', formats: FASTQ }],
    outputs: [{ id: 'trimmed', label: 'trimmed reads', formats: ['fastq'] }],
  },
  {
    toolID: 'tool-mash', name: 'Mash', category: 'Analyze', version: '2.3',
    description: 'Fast genome distance estimation.',
    inputs: [{ id: 'sequences', label: 'Sequences', formats: [...FASTA, ...FASTQ] }],
    outputs: [{ id: 'distances', label: 'distances', formats: ['tsv'] }],
  },
  {
    toolID: 'tool-seqkit', name: 'SeqKit Stats', category: 'Analyze', version: '2.8',
    description: 'Simple statistics for sequence files.',
    inputs: [{ id: 'sequences', label: 'Sequences', formats: [...FASTA, ...FASTQ] }],
    outputs: [{ id: 'stats', label: 'stats', formats: ['tsv'] }],
  },
  {
    toolID: 'tool-spades', name: 'SPAdes', category: 'Assembly', version: '3.15',
    description: 'De novo genome assembler (paired reads).',
    inputs: [
      { id: 'forward', label: 'Forward Reads', formats: FASTQ },
      { id: 'reverse', label: 'Reverse Reads', formats: FASTQ },
    ],
    outputs: [
      { id: 'contigs', label: 'contigs', formats: ['fasta'] },
      { id: 'log', label: 'log', formats: ['txt'] },
    ],
  },
  {
    toolID: 'tool-shovill', name: 'Shovill', category: 'Assembly', version: '1.1',
    description: 'Fast assembly pipeline around SPAdes.',
    inputs: [{ id: 'sequenceReads', label: 'Sequence Reads', formats: FASTQ }],
    outputs: [{ id: 'contigs', label: 'contigs', formats: ['fasta'] }],
  },
  {
    toolID: 'tool-prokka', name: 'Prokka', category: 'Annotation', version: '1.14',
    description: 'Annotates bacterial genomes.',
    inputs: [{ id: 'contigs', label: 'Contigs', formats: ['fasta'] }],
    outputs: [
      { id: 'annotation', label: 'annotation', formats: ['gff'] },
      { id: 'summary', label: 'summary', formats: ['txt'] },
    ],
  },
  {
    toolID: 'tool-spotyping', name: 'SpoTyping', category: 'Annotation', version: '1.0',
    description: 'Spoligotyping from sequence reads or assemblies.',
    inputs: [{ id: 'sequenceReads', label: 'Sequence Reads', formats: [...FASTA, ...FASTQ] }],
    outputs: [{ id: 'output', label: 'output', formats: ['txt'] }],
  },
]

export const getTool = (id: string) => DUMMY_TOOLS.find((t) => t.toolID === id)