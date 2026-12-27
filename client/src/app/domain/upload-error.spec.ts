import { uploadErrorMessage } from './upload-error';

describe('uploadErrorMessage', () => {
  it('prefers the message the server sent', () => {
    expect(uploadErrorMessage({ status: 400, error: { message: 'That file type is not allowed.' } }))
      .toBe('That file type is not allowed.');
  });

  it('prefers the server message even on a status it knows', () => {
    expect(uploadErrorMessage({ status: 503, error: { message: 'Storage is down for maintenance.' } }))
      .toBe('Storage is down for maintenance.');
  });

  it('explains that storage is unavailable', () => {
    expect(uploadErrorMessage({ status: 503, error: null }))
      .toBe('Attachments are unavailable right now.');
  });

  it('explains a file that is too large', () => {
    expect(uploadErrorMessage({ status: 413 })).toBe('That file is too large.');
  });

  it('explains a conversation that has gone', () => {
    expect(uploadErrorMessage({ status: 404 })).toBe('That conversation is no longer available.');
  });

  it('explains an expired session', () => {
    expect(uploadErrorMessage({ status: 401 })).toBe('Your session expired. Sign in again.');
    expect(uploadErrorMessage({ status: 403 })).toBe('Your session expired. Sign in again.');
  });

  it('treats a status of zero as a connection problem', () => {
    expect(uploadErrorMessage({ status: 0 })).toBe('Upload failed — check your connection.');
  });

  it('falls back for an unmapped status', () => {
    expect(uploadErrorMessage({ status: 500 })).toBe('Upload failed.');
  });

  it('survives a failure that is not an http error at all', () => {
    expect(uploadErrorMessage(new Error('boom'))).toBe('Upload failed.');
    expect(uploadErrorMessage(null)).toBe('Upload failed.');
    expect(uploadErrorMessage(undefined)).toBe('Upload failed.');
    expect(uploadErrorMessage('oops')).toBe('Upload failed.');
  });

  it('ignores a blank server message', () => {
    expect(uploadErrorMessage({ status: 503, error: { message: '   ' } }))
      .toBe('Attachments are unavailable right now.');
  });
})
