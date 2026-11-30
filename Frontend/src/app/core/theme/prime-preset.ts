// -----------------------------------------------------------------------------
// EnterpriseManagement Design System — PrimeNG Aura Semantic Preset Alignment
// -----------------------------------------------------------------------------

import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

/**
 * EnterprisePreset
 *
 * Aligns PrimeNG's Aura preset semantic tokens with EnterpriseManagement's
 * Nordic Light & Midnight Dark Teal design system across Light and Dark schemes.
 */
export const EnterprisePreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{teal.50}',
      100: '{teal.100}',
      200: '{teal.200}',
      300: '{teal.300}',
      400: '{teal.400}',
      500: '{teal.500}',
      600: '{teal.600}',
      700: '{teal.700}',
      800: '{teal.800}',
      900: '{teal.900}',
      950: '{teal.950}',
    },
    colorScheme: {
      light: {
        surface: {
          0: '#ffffff',
          50: '{slate.50}',
          100: '{slate.100}',
          200: '{slate.200}',
          300: '{slate.300}',
          400: '{slate.400}',
          500: '{slate.500}',
          600: '{slate.600}',
          700: '{slate.700}',
          800: '{slate.800}',
          900: '{slate.900}',
          950: '{slate.950}',
        },
        primary: {
          color: '#0d9488',
          contrastColor: '#ffffff',
          hoverColor: '#0f766e',
          activeColor: '#115e59',
        },
        text: {
          color: '#0f172a',
          hoverColor: '#0f172a',
          mutedColor: '#64748b',
          hoverMutedColor: '#475569',
        },
        content: {
          background: '#ffffff',
          hoverBackground: '#f1f5f9',
          borderColor: '#e2e8f0',
          color: '#0f172a',
          hoverColor: '#0f172a',
        },
        formField: {
          background: '#ffffff',
          borderColor: '#e2e8f0',
          hoverBorderColor: '#cbd5e1',
          focusBorderColor: '#0d9488',
          color: '#0f172a',
          placeholderColor: '#64748b',
        },
        overlay: {
          popover: {
            background: '#ffffff',
            borderColor: '#e2e8f0',
            color: '#0f172a',
          },
          modal: {
            background: '#ffffff',
            borderColor: '#e2e8f0',
            color: '#0f172a',
          },
        },
      },
      dark: {
        surface: {
          0: '#ffffff',
          50: '{slate.950}',
          100: '{slate.900}',
          200: '{slate.800}',
          300: '{slate.700}',
          400: '{slate.600}',
          500: '{slate.500}',
          600: '{slate.400}',
          700: '{slate.300}',
          800: '{slate.200}',
          900: '{slate.100}',
          950: '{slate.50}',
        },
        primary: {
          color: '#14b8a6',
          contrastColor: '#0f172a',
          hoverColor: '#2dd4bf',
          activeColor: '#0d9488',
        },
        text: {
          color: '#f8fafc',
          hoverColor: '#ffffff',
          mutedColor: '#94a3b8',
          hoverMutedColor: '#cbd5e1',
        },
        content: {
          background: '#111c44',
          hoverBackground: '#1e293b',
          borderColor: '#1e293b',
          color: '#f8fafc',
          hoverColor: '#ffffff',
        },
        formField: {
          background: '#162038',
          borderColor: '#1e293b',
          hoverBorderColor: '#334155',
          focusBorderColor: '#14b8a6',
          color: '#f8fafc',
          placeholderColor: '#94a3b8',
        },
        overlay: {
          popover: {
            background: '#162038',
            borderColor: '#1e293b',
            color: '#f8fafc',
          },
          modal: {
            background: '#111c44',
            borderColor: '#1e293b',
            color: '#f8fafc',
          },
        },
      },
    },
  },
});
