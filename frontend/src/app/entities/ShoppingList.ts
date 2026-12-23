import { ShoppingListItem } from "./ShoppingListItem";

export interface ShoppingList {
  id: number;
  name: string;
  /** set when the list has been put aside */
  archivedAt?: string | null;
  shoppingListItem?: ShoppingListItem[];
}
