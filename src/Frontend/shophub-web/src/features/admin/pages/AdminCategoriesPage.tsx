import { useState } from 'react';

import {
    Alert,
    Button,
    Dialog,
    DialogActions,
    DialogContent,
    DialogTitle,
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

import AddIcon from '@mui/icons-material/Add';

import {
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

import { DeleteConfirmationDialog }
    from '../components/DeleteConfirmationDialog';

import type { AdminCategory }
    from '../types/admin.types';

const categorySchema = z.object({
    name: z
        .string()
        .trim()
        .min(1, 'Category name is required.')
        .max(100, 'Category name cannot exceed 100 characters.'),

    description: z
        .string()
        .trim()
        .max(500, 'Description cannot exceed 500 characters.'),
});

type CategoryForm = z.infer<typeof categorySchema>;

const defaultValues: CategoryForm = {
    name: '',
    description: '',
};

export function AdminCategoriesPage() {
    const queryClient = useQueryClient();

    const [dialogOpen, setDialogOpen] = useState(false);

    const [editing, setEditing] =
        useState<AdminCategory | null>(null);

    const [deleting, setDeleting] =
        useState<AdminCategory | null>(null);

    const [message, setMessage] = useState('');

    const categories = useQuery({
        queryKey: ['admin', 'categories'],
        queryFn: adminApi.getCategories,
    });

    const form = useForm<CategoryForm>({
        resolver: zodResolver(categorySchema),
        defaultValues,
    });

    async function invalidateCatalog() {
        await Promise.all([
            queryClient.invalidateQueries({
                queryKey: ['admin', 'categories'],
            }),

            queryClient.invalidateQueries({
                queryKey: ['categories'],
            }),

            queryClient.invalidateQueries({
                queryKey: ['products'],
            }),

            queryClient.invalidateQueries({
                queryKey: ['admin', 'products'],
            }),
        ]);
    }

    const saveMutation = useMutation({
        mutationFn: (values: CategoryForm) =>
            editing
                ? adminApi.updateCategory(editing.id, values)
                : adminApi.createCategory(values),

        retry: false,

        onSuccess: async () => {
            setDialogOpen(false);
            setEditing(null);
            setMessage('Category saved successfully.');

            await invalidateCatalog();
        },
    });

    const deleteMutation = useMutation({
        mutationFn: adminApi.deleteCategory,

        retry: false,

        onSuccess: async () => {
            setDeleting(null);
            setMessage('Category deleted successfully.');

            await invalidateCatalog();
        },
    });

    const isBusy =
        saveMutation.isPending ||
        deleteMutation.isPending;

    function openCreate() {
        setEditing(null);
        setMessage('');

        saveMutation.reset();
        deleteMutation.reset();

        form.reset(defaultValues);

        setDialogOpen(true);
    }

    function openEdit(category: AdminCategory) {
        setEditing(category);
        setMessage('');

        saveMutation.reset();
        deleteMutation.reset();

        form.reset({
            name: category.name,
            description: category.description ?? '',
        });

        setDialogOpen(true);
    }

    function closeDialog() {
        if (saveMutation.isPending) {
            return;
        }

        setDialogOpen(false);
        setEditing(null);

        saveMutation.reset();
        form.reset(defaultValues);
    }

    function openDelete(category: AdminCategory) {
        setMessage('');
        deleteMutation.reset();
        setDeleting(category);
    }

    function closeDeleteDialog() {
        if (deleteMutation.isPending) {
            return;
        }

        setDeleting(null);
    }

    function confirmDelete() {
        if (!deleting || deleteMutation.isPending) {
            return;
        }

        deleteMutation.mutate(deleting.id, {
            onError: () => {
                setDeleting(null);
            },
        });
    }

    const onSubmit = form.handleSubmit((values) => {
        if (isBusy) {
            return;
        }

        saveMutation.mutate(values);
    });

    return (
        <>
            <AdminPageHeader
                title="Categories"
                description="Manage product categories."
                action={
                    <Button
                        variant="contained"
                        startIcon={<AddIcon />}
                        onClick={openCreate}
                        disabled={isBusy}
                    >
                        Add category
                    </Button>
                }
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

                {deleteMutation.error && (
                    <Alert
                        severity="error"
                        onClose={() => deleteMutation.reset()}
                    >
                        {deleteMutation.error.message}
                    </Alert>
                )}

                <AdminQueryState
                    isPending={categories.isPending}
                    error={categories.error}
                    isEmpty={categories.data?.length === 0}
                    onRetry={() => void categories.refetch()}
                >
                    <TableContainer
                        component={Paper}
                        variant="outlined"
                    >
                        <Table
                            aria-label="Product categories"
                            sx={{ minWidth: 500 }}
                        >
                            <TableHead>
                                <TableRow>
                                    <TableCell>
                                        Name
                                    </TableCell>

                                    <TableCell>
                                        Description
                                    </TableCell>

                                    <TableCell align="right">
                                        Actions
                                    </TableCell>
                                </TableRow>
                            </TableHead>

                            <TableBody>
                                {categories.data?.map((category) => (
                                    <TableRow
                                        key={category.id}
                                        hover
                                    >
                                        <TableCell>
                                            {category.name}
                                        </TableCell>

                                        <TableCell>
                                            {category.description || '—'}
                                        </TableCell>

                                        <TableCell align="right">
                                            <Stack
                                                direction="row"
                                                spacing={1}
                                                sx={{
                                                    justifyContent: 'flex-end',
                                                }}
                                            >
                                                <Button
                                                    size="small"
                                                    disabled={isBusy}
                                                    onClick={() => openEdit(category)}
                                                >
                                                    Edit
                                                </Button>

                                                <Button
                                                    size="small"
                                                    color="error"
                                                    disabled={isBusy}
                                                    onClick={() => openDelete(category)}
                                                >
                                                    Delete
                                                </Button>
                                            </Stack>
                                        </TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                </AdminQueryState>
            </Stack>

            <Dialog
                open={dialogOpen}
                fullWidth
                maxWidth="sm"
                onClose={closeDialog}
            >
                <form
                    onSubmit={onSubmit}
                    noValidate
                >
                    <DialogTitle>
                        {editing
                            ? 'Edit category'
                            : 'Create category'}
                    </DialogTitle>

                    <DialogContent>
                        <Stack
                            spacing={2}
                            sx={{ pt: 1 }}
                        >
                            {saveMutation.error && (
                                <Alert severity="error">
                                    {saveMutation.error.message}
                                </Alert>
                            )}

                            <Controller
                                name="name"
                                control={form.control}
                                render={({
                                    field: { ref, ...field },
                                    fieldState,
                                }) => (
                                    <TextField
                                        {...field}
                                        inputRef={ref}
                                        label="Name"
                                        fullWidth
                                        required
                                        autoFocus
                                        disabled={saveMutation.isPending}
                                        error={!!fieldState.error}
                                        helperText={fieldState.error?.message}
                                    />
                                )}
                            />

                            <Controller
                                name="description"
                                control={form.control}
                                render={({
                                    field: { ref, ...field },
                                    fieldState,
                                }) => (
                                    <TextField
                                        {...field}
                                        inputRef={ref}
                                        label="Description"
                                        fullWidth
                                        multiline
                                        minRows={3}
                                        disabled={saveMutation.isPending}
                                        error={!!fieldState.error}
                                        helperText={fieldState.error?.message}
                                    />
                                )}
                            />
                        </Stack>
                    </DialogContent>

                    <DialogActions>
                        <Button
                            disabled={saveMutation.isPending}
                            onClick={closeDialog}
                        >
                            Cancel
                        </Button>

                        <Button
                            type="submit"
                            variant="contained"
                            disabled={isBusy}
                        >
                            {saveMutation.isPending
                                ? 'Saving...'
                                : 'Save'}
                        </Button>
                    </DialogActions>
                </form>
            </Dialog>

            <DeleteConfirmationDialog
                open={deleting !== null}
                title="Delete category"
                description={
                    `Delete "${deleting?.name ?? ''}"? ` +
                    'Categories containing products cannot be deleted.'
                }
                isPending={deleteMutation.isPending}
                onClose={closeDeleteDialog}
                onConfirm={confirmDelete}
            />
        </>
    );
}