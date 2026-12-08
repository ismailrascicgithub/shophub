import { useState } from 'react';

import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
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
  Typography,
} from '@mui/material';

import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';

import {
  Controller,
  useForm,
} from 'react-hook-form';

import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';

import { adminApi } from '../api/adminApi';

import { AdminPageHeader }
  from '../components/AdminPageHeader';

import { AdminQueryState }
  from '../components/AdminQueryState';

import type {
  AdminProduct,
  AdminStockItem,
  UpdateStockRequest,
} from '../types/admin.types';

const stockSchema = z.object({
  availableQuantity: z
    .number()
    .int('Quantity must be a whole number.')
    .min(0, 'Quantity cannot be negative.')
    .max(1000000, 'Quantity cannot exceed 1,000,000.'),
});

type StockForm = z.infer<typeof stockSchema>;

interface StockSelection {
  product: AdminProduct;
  stock?: AdminStockItem;
}

export function AdminInventoryPage() {
  const queryClient = useQueryClient();

  const [page, setPage] = useState(1);

  const [selected, setSelected] =
    useState<StockSelection | null>(null);

  const [message, setMessage] = useState('');

  const inventory = useQuery({
    queryKey: ['admin', 'inventory'],
    queryFn: adminApi.getInventory,
  });

  const products = useQuery({
    queryKey: ['admin', 'products', page, ''],
    queryFn: () => adminApi.getProducts(page),
    placeholderData: keepPreviousData,
  });

  const form = useForm<StockForm>({
    resolver: zodResolver(stockSchema),

    defaultValues: {
      availableQuantity: 0,
    },
  });

  const mutation = useMutation({
    mutationFn: ({
      productId,
      request,
    }: {
      productId: string;
      request: UpdateStockRequest;
    }) => adminApi.updateStock(productId, request),

    retry: false,

    onSuccess: async () => {
      setSelected(null);
      setMessage('Stock updated successfully.');

      await Promise.all([
        queryClient.invalidateQueries({
          queryKey: ['admin', 'inventory'],
        }),

        queryClient.invalidateQueries({
          queryKey: ['inventory'],
        }),

        queryClient.invalidateQueries({
          queryKey: ['availability'],
        }),
      ]);
    },
  });

  const stockByProduct = new Map(
    inventory.data?.map((item) => [
      item.productId,
      item,
    ]) ?? [],
  );

  const totalPages = Math.max(
    1,
    Math.ceil(
      (products.data?.totalCount ?? 0) /
        (products.data?.pageSize ?? 20),
    ),
  );

  function openEdit(product: AdminProduct) {
    if (mutation.isPending) {
      return;
    }

    const stock = stockByProduct.get(product.id);

    mutation.reset();
    setMessage('');

    setSelected({
      product,
      stock,
    });

    form.reset({
      availableQuantity:
        stock?.availableQuantity ?? 0,
    });
  }

  function closeDialog() {
    if (mutation.isPending) {
      return;
    }

    setSelected(null);
    mutation.reset();
  }

  const onSubmit = form.handleSubmit((values) => {
    if (!selected || mutation.isPending) {
      return;
    }

    mutation.mutate({
      productId: selected.product.id,
      request: {
        availableQuantity: values.availableQuantity,
        rowVersion: selected.stock?.rowVersion,
      },
    });
  });

  return (
    <>
      <AdminPageHeader
        title="Inventory"
        description="Manage available stock and monitor reservations."
      />

      <Stack spacing={2}>
        {message && (
          <Alert
            severity="success"
            onClose={() => setMessage('')}
          >
            {message}
          </Alert>
        )}

        <AdminQueryState
          isPending={
            inventory.isPending ||
            products.isPending
          }
          error={
            inventory.error ??
            products.error
          }
          isEmpty={
            products.data?.items.length === 0
          }
          onRetry={() => {
            void inventory.refetch();
            void products.refetch();
          }}
        >
          <TableContainer
            component={Paper}
            variant="outlined"
          >
            <Table
              aria-label="Product inventory"
              sx={{ minWidth: 650 }}
            >
              <TableHead>
                <TableRow>
                  <TableCell>Product</TableCell>

                  <TableCell>SKU</TableCell>

                  <TableCell align="right">
                    Available
                  </TableCell>

                  <TableCell align="right">
                    Reserved
                  </TableCell>

                  <TableCell align="right">
                    Total
                  </TableCell>

                  <TableCell align="right">
                    Actions
                  </TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {products.data?.items.map((product) => {
                  const stock =
                    stockByProduct.get(product.id);

                  const available =
                    stock?.availableQuantity ?? 0;

                  const reserved =
                    stock?.reservedQuantity ?? 0;

                  return (
                    <TableRow
                      key={product.id}
                      hover
                    >
                      <TableCell>
                        {product.name}

                        {!stock && (
                          <Typography
                            variant="caption"
                            color="text.secondary"
                            sx={{
                              display: 'block',
                            }}
                          >
                            Not initialized
                          </Typography>
                        )}
                      </TableCell>

                      <TableCell>
                        {product.sku}
                      </TableCell>

                      <TableCell align="right">
                        {available}
                      </TableCell>

                      <TableCell align="right">
                        {reserved}
                      </TableCell>

                      <TableCell align="right">
                        {available + reserved}
                      </TableCell>

                      <TableCell align="right">
                        <Button
                          size="small"
                          disabled={
                            mutation.isPending ||
                            inventory.isFetching ||
                            products.isFetching
                          }
                          onClick={() => openEdit(product)}
                        >
                          Update stock
                        </Button>
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          </TableContainer>
        </AdminQueryState>

        <Pagination
          page={page}
          count={totalPages}
          disabled={
            products.isFetching ||
            mutation.isPending
          }
          onChange={(_, value) => setPage(value)}
        />
      </Stack>

      <Dialog
        open={selected !== null}
        fullWidth
        maxWidth="xs"
        onClose={closeDialog}
      >
        <form
          onSubmit={onSubmit}
          noValidate
        >
          <DialogTitle>
            Update stock
          </DialogTitle>

          <DialogContent>
            <Stack
              spacing={2}
              sx={{ pt: 1 }}
            >
              <Typography
                sx={{ fontWeight: 600 }}
              >
                {selected?.product.name}
              </Typography>

              <Typography color="text.secondary">
                Reserved quantity:{' '}
                {selected?.stock?.reservedQuantity ?? 0}
              </Typography>

              <Alert severity="info">
                This operation replaces the available quantity.
                Existing reservations are not modified.
              </Alert>

              {mutation.error && (
                <Alert severity="error">
                  {mutation.error.message}
                </Alert>
              )}

              <Controller
                name="availableQuantity"
                control={form.control}
                render={({
                  field: { ref, onChange, value, ...field },
                  fieldState,
                }) => (
                  <TextField
                    {...field}
                    inputRef={ref}
                    label="Available quantity"
                    type="number"
                    fullWidth
                    required
                    autoFocus
                    disabled={mutation.isPending}
                    value={
                      Number.isNaN(value) ? '' : value
                    }
                    onChange={(event) => {
                      const input = event.target.value;

                      onChange(
                        input === ''
                          ? NaN
                          : Number(input),
                      );
                    }}
                    slotProps={{
                      htmlInput: {
                        min: 0,
                        max: 1000000,
                        step: 1,
                      },
                    }}
                    error={!!fieldState.error}
                    helperText={
                      fieldState.error?.message
                    }
                  />
                )}
              />
            </Stack>
          </DialogContent>

          <DialogActions>
            <Button
              disabled={mutation.isPending}
              onClick={closeDialog}
            >
              Cancel
            </Button>

            <Button
              type="submit"
              variant="contained"
              disabled={mutation.isPending}
            >
              {mutation.isPending
                ? 'Saving...'
                : 'Save'}
            </Button>
          </DialogActions>
        </form>
      </Dialog>
    </>
  );
}
