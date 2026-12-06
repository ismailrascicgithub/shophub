import { useState } from 'react'
import type { FormEvent } from 'react'

import {
  Button,
  MenuItem,
  Paper,
  Stack,
  TextField,
} from '@mui/material'

import SearchIcon from '@mui/icons-material/Search'

import type {
  Category,
} from '../types/catalog.types'

interface ProductFiltersFormProps {
  search: string
  categoryId: string
  categories: Category[]

  onApply: (
    search: string,
    categoryId: string,
  ) => void

  onReset: () => void
}

export function ProductFiltersForm({
  search,
  categoryId,
  categories,
  onApply,
  onReset,
}: ProductFiltersFormProps) {
  const [searchInput, setSearchInput] =
    useState(search)

  const [selectedCategory, setSelectedCategory] =
    useState(categoryId)

  function handleSubmit(
    event: FormEvent<HTMLFormElement>,
  ) {
    event.preventDefault()

    onApply(
      searchInput.trim(),
      selectedCategory,
    )
  }

  return (
    <Paper
      component="form"
      variant="outlined"
      onSubmit={handleSubmit}
      sx={{ p: 2 }}
    >
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={2}
      >
        <TextField
          label="Search products"
          value={searchInput}
          onChange={(event) =>
            setSearchInput(event.target.value)
          }
          slotProps={{
            htmlInput: {
              maxLength: 100,
            },
          }}
        />

        <TextField
          select
          label="Category"
          value={selectedCategory}
          onChange={(event) =>
            setSelectedCategory(event.target.value)
          }
          sx={{ maxWidth: { md: 280 } }}
        >
          <MenuItem value="">
            All categories
          </MenuItem>

          {selectedCategory &&
            !categories.some(
              (category) =>
                category.id === selectedCategory,
            ) && (
              <MenuItem value={selectedCategory}>
                Selected category
              </MenuItem>
            )}

          {categories.map((category) => (
            <MenuItem
              key={category.id}
              value={category.id}
            >
              {category.name}
            </MenuItem>
          ))}
        </TextField>

        <Button
          type="submit"
          variant="contained"
          startIcon={<SearchIcon />}
          sx={{ minWidth: 120 }}
        >
          Search
        </Button>

        <Button
          type="button"
          onClick={() => {
            setSearchInput('')
            setSelectedCategory('')
            onReset()
          }}
        >
          Reset
        </Button>
      </Stack>
    </Paper>
  )
}