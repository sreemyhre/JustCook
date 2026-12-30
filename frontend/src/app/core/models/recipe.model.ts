import { IngredientDto, CreateIngredientDto } from './ingredient.model';
import { TagDto } from './tag.model';

export interface RecipeDto {
  id: number;
  userId: number;
  name: string;
  description: string;
  servingSize: number;
  prepTimeMinutes: number;
  cookTimeMinutes: number;
  instructions: string;
  imageUrl: string;
  lastCookedDate: string | null;
  cookCount: number;
  createdAt: string;
  ingredients: IngredientDto[];
  tags: TagDto[];
}

export interface CreateRecipeDto {
  userId: number;
  name: string;
  description: string;
  servingSize: number;
  prepTimeMinutes: number;
  cookTimeMinutes: number;
  instructions: string;
  imageUrl: string;
  ingredients: CreateIngredientDto[];
  tagIds: number[];
}

/** Recipe fields read from pasted text by AI. Not saved until the user submits the form. */
export interface ParsedRecipeDto {
  name: string;
  description: string | null;
  servingSize: number;
  prepTimeMinutes: number;
  cookTimeMinutes: number;
  instructions: string | null;
  ingredients: { name: string; quantity: number; unit: string | null; isStaple: boolean }[];
}

export interface UpdateRecipeDto {
  name: string;
  description: string;
  servingSize: number;
  prepTimeMinutes: number;
  cookTimeMinutes: number;
  instructions: string;
  imageUrl: string;
  ingredients: CreateIngredientDto[];
  tagIds: number[];
}
