import { suggestFileName } from './download.dialog';

describe('suggestFileName', () => {
  const names = { projectName: 'Shop', releaseName: 'R2.4', databaseName: 'AuthDB' };

  it('joins project, release, database and environment', () => {
    expect(suggestFileName(names, 'PROD')).toBe('Shop R2.4 AuthDB PROD.sql');
  });

  it('leaves out an empty environment', () => {
    expect(suggestFileName(names, '  ')).toBe('Shop R2.4 AuthDB.sql');
  });

  it('replaces characters that are invalid in file names', () => {
    expect(suggestFileName({ ...names, releaseName: 'R2/4' }, 'QA:1')).toBe('Shop R2_4 AuthDB QA_1.sql');
  });
});
