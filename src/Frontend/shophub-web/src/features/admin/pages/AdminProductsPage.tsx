import { useState } from 'react';
import {
  Alert,
  Button,
  Checkbox,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  MenuItem,
  Pagination,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
} from '@mui/material';
import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { Controller, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { adminApi } from '../api/adminApi';
import { AdminPageHeader } from '../components/AdminPageHeader';
import { AdminQueryState } from '../components/AdminQueryState';
import { DeleteConfirmationDialog } from '../components/DeleteConfirmationDialog';
import type {
  AdminProduct,
  ProductRequest,
} from '../types/admin.types';

const productSchema = z.object({
  categoryId: z.guid(),
  name: z.string().trim().min(1).max(200),
  description: z.string().trim().min(1).max(2000),
  sku: z.string().trim().min(1).max(50),
  price: z.number().finite().positive().max(999999.99)
    .multipleOf(0.01),
  imageUrl: z.string().trim().max(2048).refine(
    (value) => {
      if (!value) return true;

      try {
        const url = new URL(value);
        return ['http:', 'https:'].includes(url.protocol);
      } catch {
        return false;
      }
    },
    'Enter a valid HTTP or HTTPS URL.',
  ),
  isActive: z.boolean(),
});

type ProductForm = z.infer<typeof productSchema>;

const defaultValues: ProductForm = {
  categoryId: '',
  name: '',
  description: '',
  sku: '',
  price: 0,
  imageUrl: '',
  isActive: true,
};

export function AdminProductsPage() {
  const queryClient = useQueryClient();

  const [page, setPage] = useState(1);
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<AdminProduct | null>(null);
  const [deactivating, setDeactivating] =
    useState<AdminProduct | null>(null);
  const [message, setMessage] = useState('');

  const products = useQuery({
    queryKey: ['admin', 'products', page, search],
    queryFn: () => adminApi.getProducts(page, search),
    placeholderData: keepPreviousData,
  });

  const categories = useQuery({
    queryKey: ['admin', 'categories'],
    queryFn: adminApi.getCategories,
  });

  const form = useForm<ProductForm>({
    resolver: zodResolver(productSchema),
    defaultValues,
  });

  async function invalidateProducts() {
    await Promise.all([
      queryClient.invalidateQueries({
        queryKey: ['admin', 'products'],
      }),
      queryClient.invalidateQueries({
        queryKey: ['products'],
      }),
      queryClient.invalidateQueries({
        queryKey: ['product'],
      }),
    ]);
  }

  const saveMutation = useMutation({
    mutationFn: (values: ProductForm) => {
      const request: ProductRequest = {
        ...values,
        imageUrl: values.imageUrl || null,
      };

      return editing
        ? adminApi.updateProduct(editing.id, { ...request, rowVersion: editing.rowVersion })
        : adminApi.createProduct(request);
    },

    onError: invalidateProducts,
    onSuccess: async () => {
      setDialogOpen(false);
      setMessage('Product saved successfully.');
      await invalidateProducts();
    },
  });

  const deactivateMutation = useMutation({
    mutationFn: adminApi.deactivateProduct,

    onError: invalidateProducts,
    onSuccess: async () => {
      setDeactivating(null);
      setMessage('Product deactivated successfully.');
      await invalidateProducts();
    },
  });

  function openCreate() {
    setEditing(null);
    setMessage('');
    saveMutation.reset();
    form.reset(defaultValues);
    setDialogOpen(true);
  }

  function openEdit(product: AdminProduct) {
    setEditing(product);
    setMessage('');
    saveMutation.reset();

    form.reset({
      categoryId: product.categoryId,
      name: product.name,
      description: product.description,
      sku: product.sku,
      price: product.price,
      imageUrl: product.imageUrl ?? '',
      isActive: product.isActive,
    });

    setDialogOpen(true);
  }

  const totalPages = Math.max(
    1,
    Math.ceil(
      (products.data?.totalCount ?? 0) /
        (products.data?.pageSize ?? 20),
    ),
  );

  return (
    <>
      <AdminPageHeader
        title="Products"
        description="Manage the product catalog."
        action={
          <Button
            variant="contained"
            onClick={openCreate}
            disabled={!categories.data?.length}
          >
            Add product
          </Button>
        }
      />

      <Stack spacing={2}>
        {message && (
          <Alert severity="success" onClose={() => setMessage('')}>
            {message}
          </Alert>
        )}

        {deactivateMutation.error && (
          <Alert severity="error">
            {deactivateMutation.error.message}
          </Alert>
        )}

        {categories.error && (
          <Alert severity="error">
            Categories could not be loaded.
          </Alert>
        )}

        <Stack
          component="form"
          direction={{ xs: 'column', sm: 'row' }}
          spacing={2}
          onSubmit={(event) => {
            event.preventDefault();
            setPage(1);
            setSearch(searchInput.trim());
          }}
        >
          <TextField
            label="Search products"
            size="small"
            value={searchInput}
            onChange={(event) => setSearchInput(event.target.value)}
            fullWidth
          />

          <Button type="submit" variant="outlined">
            Search
          </Button>

          <Button
            onClick={() => {
              setSearchInput('');
              setSearch('');
              setPage(1);
            }}
          >
            Clear
          </Button>
        </Stack>

        <AdminQueryState
          isPending={products.isPending}
          error={products.error}
          isEmpty={products.data?.items.length === 0}
          onRetry={() => void products.refetch()}
        >
          <TableContainer component={Paper} variant="outlined">
            <Table sx={{ minWidth: 750 }}>
              <TableHead>
                <TableRow>
                  <TableCell>Name</TableCell>
                  <TableCell>SKU</TableCell>
                  <TableCell>Category</TableCell>
                  <TableCell align="right">Price</TableCell>
                  <TableCell>Status</TableCell>
                  <TableCell align="right">Actions</TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {products.data?.items.map((product) => (
                  <TableRow key={product.id}>
                    <TableCell>{product.name}</TableCell>
                    <TableCell>{product.sku}</TableCell>

                    <TableCell>
                      {categories.data?.find(
                        (category) => category.id === product.categoryId,
                      )?.name ?? '—'}
                    </TableCell>

                    <TableCell align="right">
                      {product.price.toFixed(2)}
                    </TableCell>

                    <TableCell>
                      <Chip
                        size="small"
                        label={product.isActive ? 'Active' : 'Inactive'}
                        color={product.isActive ? 'success' : 'default'}
                      />
                    </TableCell>

                    <TableCell align="right">
                      <Button onClick={() => openEdit(product)}>
                        Edit
                      </Button>

                      <Button
                        color="error"
                        disabled={!product.isActive}
                        onClick={() => {
                          deactivateMutation.reset();
                          setDeactivating(product);
                        }}
                      >
                        Deactivate
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </AdminQueryState>

        <Pagination
          page={page}
          count={totalPages}
          disabled={products.isFetching}
          onChange={(_, value) => setPage(value)}
        />
      </Stack>

      <Dialog
        open={dialogOpen}
        fullWidth
        maxWidth="sm"
        onClose={
          saveMutation.isPending
            ? undefined
            : () => setDialogOpen(false)
        }
      >
        <form
          onSubmit={form.handleSubmit((values) =>
            saveMutation.mutate(values),
          )}
        >
          <DialogTitle>
            {editing ? 'Edit product' : 'Create product'}
          </DialogTitle>

          <DialogContent>
            <Stack spacing={2} sx={{ pt: 1 }}>
              {saveMutation.error && (
                <Alert severity="error">
                  {saveMutation.error.message}
                </Alert>
              )}

              <Controller
                name="categoryId"
                control={form.control}
                render={({ field, fieldState }) => (
                  <TextField
                    {...field}
                    select
                    label="Category"
                    error={!!fieldState.error}
                    helperText={fieldState.error?.message}
                  >
                    {categories.data?.map((category) => (
                      <MenuItem key={category.id} value={category.id}>
                        {category.name}
                      </MenuItem>
                    ))}
                  </TextField>
                )}
              />

              <TextField
                label="Name"
                {...form.register('name')}
                error={!!form.formState.errors.name}
                helperText={form.formState.errors.name?.message}
              />

              <TextField
                label="SKU"
                {...form.register('sku')}
                error={!!form.formState.errors.sku}
                helperText={form.formState.errors.sku?.message}
              />

              <TextField
                label="Description"
                multiline
                minRows={3}
                {...form.register('description')}
                error={!!form.formState.errors.description}
                helperText={form.formState.errors.description?.message}
              />

              <TextField
                label="Price"
                type="number"
                slotProps={{
                  htmlInput: { min: 0.01, step: 0.01 },
                }}
                {...form.register('price', { valueAsNumber: true })}
                error={!!form.formState.errors.price}
                helperText={form.formState.errors.price?.message}
              />

              <TextField
                label="Image URL"
                {...form.register('imageUrl')}
                error={!!form.formState.errors.imageUrl}
                helperText={form.formState.errors.imageUrl?.message}
              />

              <Controller
                name="isActive"
                control={form.control}
                render={({ field }) => (
                  <FormControlLabel
                    label="Active product"
                    control={
                      <Checkbox
                        checked={field.value}
                        onChange={(_, checked) => field.onChange(checked)}
                      />
                    }
                  />
                )}
              />
            </Stack>
          </DialogContent>

          <DialogActions>
            <Button
              disabled={saveMutation.isPending}
              onClick={() => setDialogOpen(false)}
            >
              Cancel
            </Button>

            <Button
              type="submit"
              variant="contained"
              disabled={saveMutation.isPending}
            >
              {saveMutation.isPending ? 'Saving...' : 'Save'}
            </Button>
          </DialogActions>
        </form>
      </Dialog>

      <DeleteConfirmationDialog
        open={deactivating !== null}
        title="Deactivate product"
        description={`Deactivate "${deactivating?.name ?? ''}"? Existing orders will remain unchanged.`}
        isPending={deactivateMutation.isPending}
        onClose={() => setDeactivating(null)}
        onConfirm={() => {
          if (deactivating) {
            deactivateMutation.mutate(deactivating, {
              onError: () => setDeactivating(null),
            });
          }
        }}
      />
    </>
  );
}
