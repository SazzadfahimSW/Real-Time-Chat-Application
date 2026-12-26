import { MessageLog } from './message-log';
import { ChatMessage } from './models';

function message(partial: Partial<ChatMessage> & { clientMessageId: string }): ChatMessage {
  return {
    id: partial.id ?? 'a'.repeat(24),
    conversationId: partial.conversationId ?? 'c1',
    from: partial.from ?? 'sazzad',
    text: partial.text ?? 'hello',
    sentAt: partial.sentAt ?? '2026-01-01T10:00:00.000Z',
    clientMessageId: partial.clientMessageId,
    attachment: partial.attachment ?? null
  };
}

describe('MessageLog', () => {
  it('accepts a message once', () => {
    const log = new MessageLog();

    expect(log.add(message({ clientMessageId: 'm1' }))).toBe(true);
    expect(log.size).toBe(1);
  });

  it('rejects a replay of the same client message id', () => {
    const log = new MessageLog();

    log.add(message({ clientMessageId: 'm1' }));

    expect(log.add(message({ clientMessageId: 'm1', text: 'resent' }))).toBe(false);
    expect(log.size).toBe(1);
    expect(log.snapshot()[0].text).toBe('hello');
  });

  it('keeps messages ordered by sentAt regardless of arrival order', () => {
    const log = new MessageLog();

    log.add(message({ clientMessageId: 'c', sentAt: '2026-01-01T10:00:02.000Z' }));
    log.add(message({ clientMessageId: 'a', sentAt: '2026-01-01T10:00:00.000Z' }));
    log.add(message({ clientMessageId: 'b', sentAt: '2026-01-01T10:00:01.000Z' }));

    expect(log.snapshot().map(x => x.clientMessageId)).toEqual(['a', 'b', 'c']);
  });

  it('breaks sentAt ties by id so ordering is total', () => {
    const log = new MessageLog();
    const sentAt = '2026-01-01T10:00:00.000Z';

    log.add(message({ clientMessageId: 'second', id: 'b'.repeat(24), sentAt }));
    log.add(message({ clientMessageId: 'first', id: 'a'.repeat(24), sentAt }));

    expect(log.snapshot().map(x => x.clientMessageId)).toEqual(['first', 'second']);
  });

  it('addMany returns only the messages it had not seen', () => {
    const log = new MessageLog();

    log.add(message({ clientMessageId: 'm1' }));

    const added = log.addMany([
      message({ clientMessageId: 'm1' }),
      message({ clientMessageId: 'm2', sentAt: '2026-01-01T10:00:01.000Z' })
    ]);

    expect(added.map(x => x.clientMessageId)).toEqual(['m2']);
    expect(log.size).toBe(2);
  });

  it('replace swaps an optimistic message for the stored one and re-sorts', () => {
    const log = new MessageLog();

    log.add(message({ clientMessageId: 'pending', id: null, sentAt: '2026-01-01T10:00:00.000Z' }));
    log.add(message({ clientMessageId: 'later', sentAt: '2026-01-01T10:00:05.000Z' }));

    log.replace('pending', message({
      clientMessageId: 'pending',
      id: 'f'.repeat(24),
      sentAt: '2026-01-01T10:00:09.000Z'
    }));

    expect(log.size).toBe(2);
    expect(log.snapshot().map(x => x.clientMessageId)).toEqual(['later', 'pending']);
    expect(log.snapshot()[1].id).not.toBeNull();
  });

  it('has() reports what the log already holds', () => {
    const log = new MessageLog();

    log.add(message({ clientMessageId: 'm1' }));

    expect(log.has('m1')).toBe(true);
    expect(log.has('m2')).toBe(false);
  });

  it('snapshot returns a copy, so callers cannot mutate the log', () => {
    const log = new MessageLog();

    log.add(message({ clientMessageId: 'm1' }));
    log.snapshot().push(message({ clientMessageId: 'injected' }));

    expect(log.size).toBe(1);
  });
});
