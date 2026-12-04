import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

export const AppPreset = definePreset(Aura, {
    semantic: {
        primary: {
            50: '#F2FBFE',
            100: '#CAF0F8',
            200: '#ADE8F4',
            300: '#90E0EF',
            400: '#48CAE4',
            500: '#00B4D8',
            600: '#0096C7',
            700: '#0077B6',
            800: '#023E8A',
            900: '#03045E',
            950: '#020345',
        },
        colorScheme: {
            light: {
                primary: {
                    color: '{primary.700}',
                    contrastColor: '#FFFFFF',
                    hoverColor: '{primary.800}',
                    activeColor: '{primary.900}',
                },
                surface: {
                    0: '#FFFFFF',
                    50: '#F9F9F9',
                    100: '#F3F3F3',
                    200: '#E5E5E5',
                    300: '#CFCFD1',
                    400: '#94959B',
                    500: '#77777F',
                    600: '#5A5A63',
                    700: '#424249',
                    800: '#2B2B31',
                    900: '#1D1D21',
                    950: '#0B0B0D',
                },
            },
        },
    },
});