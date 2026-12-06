import { createTheme } from '@mui/material/styles'

export const theme = createTheme({
  palette: {
    mode: 'light',

    primary: {
      main: '#2563eb',
      dark: '#1d4ed8',
      light: '#60a5fa',
    },

    secondary: {
      main: '#172554',
    },

    background: {
      default: '#f8fafc',
      paper: '#ffffff',
    },

    text: {
      primary: '#0f172a',
      secondary: '#64748b',
    },

    success: {
      main: '#15803d',
    },

    error: {
      main: '#b91c1c',
    },

    warning: {
      main: '#b45309',
    },
  },

  typography: {
    fontFamily: 'Roboto, Arial, sans-serif',

    h1: {
      fontWeight: 700,
      fontSize: '2.5rem',
    },

    h2: {
      fontWeight: 700,
      fontSize: '2rem',
    },

    h3: {
      fontWeight: 600,
      fontSize: '1.5rem',
    },

    button: {
      fontWeight: 600,
      textTransform: 'none',
    },
  },

  shape: {
    borderRadius: 12,
  },

  components: {
    MuiButton: {
      defaultProps: {
        disableElevation: true,
      },

      styleOverrides: {
        root: {
          borderRadius: 8,
        },
      },
    },

    MuiCard: {
      defaultProps: {
        variant: 'outlined',
      },

      styleOverrides: {
        root: {
          borderColor: '#e2e8f0',
        },
      },
    },

    MuiTextField: {
      defaultProps: {
        size: 'small',
        fullWidth: true,
      },
    },

    MuiPaper: {
      styleOverrides: {
        root: {
          backgroundImage: 'none',
        },
      },
    },
  },
})