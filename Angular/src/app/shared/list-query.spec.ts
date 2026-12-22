import { Apartment } from './apartment.model';
import { User } from './user.model';
import { filterApartments, filterUsers, ListResult, matchesSearch } from './list-query';

// 034-ui-flow-polish US3 (FR-019..FR-024): the same search, filters, sort, count and empty kind as the mobile Core.
const apt = (
  number: string,
  owner: string,
  status: Apartment['status'] = 'Arrendado',
): Apartment => ({
  id: Number(number) || 99,
  number,
  owner,
  contractStartDate: null,
  hasContract: false,
  contractFileName: null,
  status,
});

const apartments: Apartment[] = [
  apt('502', 'Laura Gómez'),
  apt('10', 'Ana Pérez'),
  apt('2', '', 'No arrendado'),
  apt('101', 'Pedro Ruiz', 'No arrendado'),
  apt('Local A', 'Tienda'),
];

const numbers = (r: ListResult<Apartment>) => r.items.map((a) => a.number);

describe('list-query', () => {
  describe('matchesSearch', () => {
    it('ignores case, accents and surrounding spaces', () => {
      expect(matchesSearch('Gómez', 'gom')).toBe(true);
      expect(matchesSearch('GOMEZ', 'gom')).toBe(true);
      expect(matchesSearch('Laura Gómez', '  GÓMEZ ')).toBe(true);
    });

    it('a blank search matches everything; a null text never matches a real search', () => {
      expect(matchesSearch('Gómez', '   ')).toBe(true);
      expect(matchesSearch(null, '  ')).toBe(true);
      expect(matchesSearch(null, 'gom')).toBe(false);
      expect(matchesSearch('Pérez', 'gom')).toBe(false);
    });
  });

  describe('filterApartments', () => {
    it('shows all sorted by number then text, with no count', () => {
      const result = filterApartments(apartments, { search: '', filter: 'Todos' });
      expect(numbers(result)).toEqual(['2', '10', '101', '502', 'Local A']);
      expect(result.countLabel).toBe('');
      expect(result.emptyKind).toBe('none');
    });

    it('searches by number and by owner, skipping a blank owner', () => {
      expect(numbers(filterApartments(apartments, { search: '10', filter: 'Todos' }))).toEqual([
        '10',
        '101',
      ]);
      expect(numbers(filterApartments(apartments, { search: 'gomez', filter: 'Todos' }))).toEqual([
        '502',
      ]);
    });

    it('combines filter and search, and counts shown of total', () => {
      const filtered = filterApartments(apartments, { search: '', filter: 'No arrendado' });
      expect(numbers(filtered)).toEqual(['2', '101']);
      expect(filtered.countLabel).toBe('2 de 5');
      const both = filterApartments(apartments, { search: 'ruiz', filter: 'No arrendado' });
      expect(numbers(both)).toEqual(['101']);
      expect(both.countLabel).toBe('1 de 5');
    });

    it('tells no records from no matches', () => {
      expect(filterApartments([], { search: 'x', filter: 'Todos' }).emptyKind).toBe('noRecords');
      const none = filterApartments(apartments, { search: 'zzz', filter: 'Todos' });
      expect(none.emptyKind).toBe('noMatches');
      expect(none.countLabel).toBe('0 de 5');
    });
  });

  describe('filterUsers', () => {
    const linked: Apartment[] = [apt('502', ''), apt('101', '')];
    linked[0].id = 1;
    linked[1].id = 2;
    const users: User[] = [
      { id: 1, username: 'owner502', role: 'ApartmentOwner', apartmentId: 1 },
      { id: 2, username: 'admin', role: 'Admin', apartmentId: null },
      { id: 3, username: 'Beatriz', role: 'ApartmentOwner', apartmentId: 2 },
    ];
    const names = (r: ListResult<User>) => r.items.map((u) => u.username);

    it('sorts by username ignoring case', () => {
      expect(names(filterUsers(users, linked, { search: '', filter: 'Todos' }))).toEqual([
        'admin',
        'Beatriz',
        'owner502',
      ]);
    });

    it('searches by username and by linked apartment number', () => {
      expect(names(filterUsers(users, linked, { search: 'beat', filter: 'Todos' }))).toEqual([
        'Beatriz',
      ]);
      expect(names(filterUsers(users, linked, { search: '101', filter: 'Todos' }))).toEqual([
        'Beatriz',
      ]);
    });

    it('filters by role with the count, and tells no records from no matches', () => {
      const owners = filterUsers(users, linked, { search: '', filter: 'Propietario' });
      expect(names(owners)).toEqual(['Beatriz', 'owner502']);
      expect(owners.countLabel).toBe('2 de 3');
      expect(names(filterUsers(users, linked, { search: '', filter: 'Administración' }))).toEqual([
        'admin',
      ]);
      expect(filterUsers([], linked, { search: '', filter: 'Todos' }).emptyKind).toBe('noRecords');
      expect(filterUsers(users, linked, { search: 'zzz', filter: 'Todos' }).emptyKind).toBe(
        'noMatches',
      );
    });
  });
});
