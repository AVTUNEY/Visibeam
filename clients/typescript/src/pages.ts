export type Page<T> = { items: T[]; total: number; page: number; limit: number };

export async function* readAll<T>(read: (page: number) => Promise<Page<T>>): AsyncGenerator<T> {
  for (let number = 1; ; number++) {
    const page = await read(number);
    yield* page.items;
    if (page.items.length === 0 || number * page.limit >= page.total) {
      return;
    }
  }
}
