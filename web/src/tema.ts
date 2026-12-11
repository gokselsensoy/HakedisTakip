import { createTheme, type MantineColorsTuple } from '@mantine/core'

const olive: MantineColorsTuple = [
  '#f3f5ee', '#e3e8d9', '#c7d1b3', '#a8b78a', '#8c9f67',
  '#6f834a', '#56693a', '#3d4f2a', '#2c3a1e', '#1e2814',
]

const gold: MantineColorsTuple = [
  '#fbf7ea', '#f4ecd0', '#e6d08e', '#dcc070', '#d2b45d',
  '#c9a84c', '#b89a40', '#a88932', '#8a7029', '#6c5820',
]

export const tema = createTheme({
  colors: { olive, gold },
  primaryColor: 'olive',
  primaryShade: 8,
  black: '#1a1a18',
  fontFamily: "'Inter Variable', system-ui, -apple-system, sans-serif",
  headings: {
    fontFamily: "'Manrope Variable', 'Inter Variable', system-ui, sans-serif",
    fontWeight: '800',
  },
  radius: { xs: '6px', sm: '10px', md: '14px', lg: '22px', xl: '999px' },
  defaultRadius: 'sm',
  shadows: {
    sm: '0 1px 2px rgba(26, 26, 24, 0.04), 0 8px 24px rgba(26, 26, 24, 0.06)',
  },
  components: {
    Button: { defaultProps: { radius: 'xl', fw: 600 } },
    Paper: { defaultProps: { radius: 'md', shadow: 'sm', withBorder: true } },
    Modal: { defaultProps: { radius: 'md', centered: true } },
    Badge: { defaultProps: { radius: 'xl' } },
    Progress: { defaultProps: { radius: 'xl', color: 'gold.5' } },
    Notification: { defaultProps: { radius: 'md' } },
  },
})
