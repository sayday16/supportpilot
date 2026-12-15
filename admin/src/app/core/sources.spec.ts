import { describe, expect, it } from 'vitest';
import { MessageSource } from './api.models';
import { citedSources } from './sources';

function source(number: number, fileName: string): MessageSource {
  return { number, documentId: `doc-${number}`, fileName, chunkIndex: 0, score: 0.6 };
}

describe('citedSources', () => {
  const sources = [source(1, 'delivery.md'), source(2, 'payment.md'), source(3, 'returns.md')];

  it('keeps only sources cited in the answer', () => {
    expect(citedSources('Delivery is 70 UAH [1]. Returns within 14 days [3].', sources)).toEqual([
      sources[0],
      sources[2],
    ]);
  });

  it('returns nothing when the answer cites no source', () => {
    expect(citedSources('I do not know.', sources)).toEqual([]);
  });

  it('does not treat [10] as [1]', () => {
    expect(citedSources('See [10].', sources)).toEqual([]);
  });
});
