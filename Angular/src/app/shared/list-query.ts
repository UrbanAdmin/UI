import { Apartment } from './apartment.model';
import { User } from './user.model';

// 034-ui-flow-polish US3 (FR-019..FR-024): the same rules and names as the mobile Core (ApartmentListQuery, UserListQuery,
// ListResult): search ignoring case, accents and spaces; search and filter combine; "N de M" while either is active.
export type ListEmptyKind = 'none' | 'noRecords' | 'noMatches';

export interface ListResult<T> {
  items: T[];
  countLabel: string;
  emptyKind: ListEmptyKind;
}

export const ALL = 'Todos';
export const APARTMENT_FILTERS = [ALL, 'Arrendado', 'No arrendado'] as const;
export const USER_FILTERS = [ALL, 'Propietario', 'Administración'] as const;

/** A list's search text and filter choice (one of APARTMENT_FILTERS or USER_FILTERS). */
export interface ListQuery {
  search: string;
  filter: string;
}

export type ApartmentListQuery = ListQuery;
export type UserListQuery = ListQuery;

export const EMPTY_QUERY: ListQuery = { search: '', filter: ALL };

const ROLE_OF_FILTER: Record<string, string> = {
  Propietario: 'ApartmentOwner',
  Administración: 'Admin',
};

const fold = (text: string | null | undefined): string =>
  (text ?? '')
    .trim()
    .normalize('NFD')
    .replace(/\p{Mn}/gu, '')
    .toLowerCase();

export function matchesSearch(text: string | null | undefined, search: string): boolean {
  const needle = fold(search);
  return needle === '' || fold(text).includes(needle);
}

// Text ignoring case, as the mobile Core's ordinal ignore-case comparer.
function compareText(a: string, b: string): number {
  const x = a.toUpperCase();
  const y = b.toUpperCase();
  return x < y ? -1 : x > y ? 1 : 0;
}

// Numbers in numeric order ("2" before "10"), then other names by text, ignoring case.
function compareNumberFirst(a: string, b: string): number {
  const aNumber = /^\d+$/.test(a);
  const bNumber = /^\d+$/.test(b);
  if (aNumber && bNumber) return Number(a) - Number(b);
  if (aNumber !== bNumber) return aNumber ? -1 : 1;
  return compareText(a, b);
}

function toResult<T>(
  shown: T[],
  total: number,
  query: { search: string; filter: string },
): ListResult<T> {
  const active = query.search.trim() !== '' || query.filter !== ALL;
  return {
    items: shown,
    countLabel: active ? `${shown.length} de ${total}` : '',
    emptyKind: total === 0 ? 'noRecords' : shown.length === 0 ? 'noMatches' : 'none',
  };
}

export function filterApartments(
  apartments: Apartment[],
  query: ApartmentListQuery,
): ListResult<Apartment> {
  const shown = apartments
    .filter((a) => query.filter === ALL || a.status === query.filter)
    .filter((a) => matchesSearch(a.number, query.search) || matchesSearch(a.owner, query.search))
    .sort((a, b) => compareNumberFirst(a.number, b.number));
  return toResult(shown, apartments.length, query);
}

export function filterUsers(
  users: User[],
  apartments: Apartment[],
  query: UserListQuery,
): ListResult<User> {
  const numberOf = new Map(apartments.map((a) => [a.id, a.number]));
  const shown = users
    .filter((u) => query.filter === ALL || ROLE_OF_FILTER[query.filter] === u.role)
    .filter(
      (u) =>
        matchesSearch(u.username, query.search) ||
        (u.apartmentId !== null && matchesSearch(numberOf.get(u.apartmentId), query.search)),
    )
    .sort((a, b) => compareText(a.username, b.username));
  return toResult(shown, users.length, query);
}
