import { groupMessages } from './grouping';
import { ChatMessage } from './models';

function at(year: number, month: number, day: number, hour = 10, minute = 0): string {
  return new Date(year, month - 1, day, hour, minute, 0, 0).toISOString();
}

function message(from: string, sentAt: string, clientMessageId: string, id: string | null = 'a'.repeat(24)): ChatMessage {
  return {
    id,
    conversationId: 'c1',
    from,
    text: 'hello',
    sentAt,
    clientMessageId,
    attachment: null
  };
}

describe('groupMessages', () => {
  const now = new Date(2026, 0, 15, 12, 0, 0);

  it('returns nothing for an empty log', () => {
    expect(groupMessages([], 'sazzad', now)).toEqual([]);
  });

  it('puts messages from different days in different sections', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 13), 'm1'),
      message('sazzad', at(2026, 1, 14), 'm2'),
      message('sazzad', at(2026, 1, 15), 'm3')
    ], 'sazzad', now);

    expect(sections.length).toBe(3);
    expect(sections.at(-1)!.label).toBe('Today');
    expect(sections.at(-2)!.label).toBe('Yesterday');
  });

  it('merges consecutive messages from one sender inside the five minute window', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1'),
      message('sazzad', at(2026, 1, 15, 10, 4), 'm2')
    ], 'sazzad', now);

    expect(sections.length).toBe(1);
    expect(sections[0].groups.length).toBe(1);
    expect(sections[0].groups[0].messages.length).toBe(2);
  });

  it('starts a new group once the five minute window lapses', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1'),
      message('sazzad', at(2026, 1, 15, 10, 6), 'm2')
    ], 'sazzad', now);

    expect(sections[0].groups.length).toBe(2);
  });

  it('starts a new group when the sender changes', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1'),
      message('rabiul', at(2026, 1, 15, 10, 1), 'm2')
    ], 'sazzad', now);

    expect(sections[0].groups.length).toBe(2);
    expect(sections[0].groups[0].mine).toBe(true);
    expect(sections[0].groups[1].mine).toBe(false);
  });

  it('marks nothing as mine when there is no signed in user', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1')
    ], null, now);

    expect(sections[0].groups[0].mine).toBe(false);
  });

  it('flags a group as pending while its last message has no stored id', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1', null)
    ], 'sazzad', now);

    expect(sections[0].groups[0].pending).toBe(true);
  });

  it('clears pending once the stored message replaces the optimistic one', () => {
    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1', 'b'.repeat(24))
    ], 'sazzad', now);

    expect(sections[0].groups[0].pending).toBe(false);
  });

  it('stamps each group with its last message time', () => {
    const last = at(2026, 1, 15, 10, 2);

    const sections = groupMessages([
      message('sazzad', at(2026, 1, 15, 10, 0), 'm1'),
      message('sazzad', last, 'm2')
    ], 'sazzad', now);

    expect(sections[0].groups[0].stamp).toBe(last);
  });
});
