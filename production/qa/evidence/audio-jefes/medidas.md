# Sonidos propios de criaturas y jefes: resumen objetivo

Generado por `tools/audio/synth/analyse_sfx.py`. **Nada de esto se ha escuchado**: son medidas numéricas de los WAV en `Assets/Audio/Sfx/` (44,1 kHz, 16 bits, mono).

Referencia (los 96 one-shots ya existentes): RMS de -35.4 a -8.8 dBFS; máxima parte de energía por encima de 5 kHz 68.3 %.

Comprobaciones por clip: receta sin NaN/inf, pico de muestra ≤ −1 dBFS, duración 0,3–6 s, RMS dentro del rango de referencia, energía >5 kHz no mayor que la del sonido existente más brillante.

| Clip | Dur. (s) | Pico (dBFS) | RMS (dBFS) | LUFS mom. máx | Centroide (Hz) | Banda dominante | sub/grave/medio/pres./agudo (%) | Ataque (s) | Caída a −20 dB (s) | Resultado |
|---|---|---|---|---|---|---|---|---|---|---|
| `ultimo_shield` | 0.97 | -6.5 | -22.1 | -21.0 | 163 | grave 120-500 | 14/86/0/0/0 | 0.01 | 0.21 | OK |
| `tell_ultimo_beam_low` | 1.74 | -11.6 | -24.0 | -21.0 | 153 | sub <120 | 76/21/4/0/0 | 0.69 | 0.36 | OK |
| `tell_ultimo_beam_high` | 1.68 | -11.5 | -25.1 | -21.0 | 342 | grave 120-500 | 0/88/11/1/0 | 0.74 | 0.27 | OK |
| `ultimo_beam` | 1.90 | -9.3 | -20.3 | -19.0 | 157 | sub <120 | 89/7/4/0/0 | 0.08 | 1.20 | OK |
| `tell_ultimo_bash` | 1.55 | -9.6 | -21.6 | -21.0 | 138 | sub <120 | 75/20/5/0/0 | 0.51 | 0.38 | OK |
| `ultimo_bash` | 1.09 | -2.6 | -18.2 | -19.0 | 126 | sub <120 | 92/3/5/1/0 | 0.13 | 0.32 | OK |
| `tell_ultimo_leap` | 1.65 | -10.2 | -23.4 | -21.0 | 297 | grave 120-500 | 2/86/12/0/0 | 0.82 | 0.27 | OK |
| `ultimo_land` | 2.26 | -1.0 | -16.5 | -17.1 | 57 | sub <120 | 95/4/1/0/0 | 0.02 | 0.38 | OK |
| `ultimo_awaken` | 3.39 | -8.2 | -22.4 | -19.0 | 172 | grave 120-500 | 30/66/4/0/0 | 1.33 | 1.19 | OK |
| `ultimo_pillars_rise` | 2.92 | -8.9 | -23.0 | -19.0 | 185 | sub <120 | 63/30/7/0/0 | 1.79 | 0.52 | OK |
| `ultimo_pillar_warn` | 1.38 | -10.2 | -24.4 | -21.0 | 320 | grave 120-500 | 0/89/10/1/0 | 0.50 | 0.26 | OK |
| `ultimo_pillar_pulse` | 1.17 | -5.0 | -19.5 | -19.0 | 91 | sub <120 | 84/15/1/0/0 | 0.09 | 0.39 | OK |
| `ultimo_defeat` | 4.28 | -4.6 | -19.7 | -17.0 | 102 | sub <120 | 84/15/1/0/0 | 0.02 | 0.96 | OK |
| `ultimo_rune_out` | 1.16 | -15.8 | -28.6 | -26.0 | 276 | grave 120-500 | 0/92/7/0/0 | 0.28 | 0.35 | OK |
| `ultimo_kneel` | 1.89 | -3.6 | -19.5 | -19.0 | 72 | sub <120 | 95/3/2/0/0 | 0.02 | 0.19 | OK |
| `tell_ahogado_rise` | 2.13 | -8.6 | -23.8 | -21.0 | 239 | grave 120-500 | 11/89/0/0/0 | 0.92 | 0.04 | OK |
| `ahogado_sink` | 2.03 | -7.3 | -22.4 | -19.0 | 199 | grave 120-500 | 41/53/6/0/0 | 0.18 | 0.39 | OK |
| `ahogado_emerge` | 2.48 | -1.8 | -17.9 | -17.0 | 112 | sub <120 | 87/6/6/0/0 | 0.08 | 0.63 | OK |
| `tell_ahogado_sweep` | 1.57 | -7.6 | -25.1 | -21.0 | 738 | medio 500-2k | 1/43/53/3/0 | 0.57 | 0.36 | OK |
| `ahogado_sweep` | 1.93 | -7.3 | -23.1 | -19.0 | 689 | grave 120-500 | 9/45/41/6/0 | 0.35 | 0.94 | OK |
| `tell_ahogado_spit` | 1.63 | -8.0 | -24.6 | -21.0 | 333 | grave 120-500 | 21/61/17/0/0 | 0.68 | 0.25 | OK |
| `ahogado_spit` | 1.05 | -7.0 | -23.1 | -21.0 | 306 | grave 120-500 | 14/78/6/3/0 | 0.02 | 0.26 | OK |
| `ahogado_glob` | 0.97 | -7.0 | -24.8 | -23.0 | 460 | sub <120 | 49/21/26/4/0 | 0.01 | 0.25 | OK |
| `ahogado_phase` | 2.84 | -4.2 | -21.0 | -19.0 | 299 | grave 120-500 | 20/65/15/0/0 | 0.65 | 1.41 | OK |
| `ahogado_defeat` | 4.11 | -2.3 | -20.6 | -17.0 | 147 | sub <120 | 63/32/5/0/0 | 0.02 | 0.20 | OK |
| `tell_sombra_punch` | 1.77 | -9.0 | -24.9 | -21.0 | 407 | grave 120-500 | 14/43/42/0/0 | 0.65 | 0.40 | OK |
| `sombra_punch` | 1.83 | -3.4 | -23.5 | -19.0 | 916 | medio 500-2k | 9/23/61/7/0 | 0.43 | 0.38 | OK |
| `tell_sombra_stomp` | 1.65 | -7.0 | -23.6 | -21.0 | 273 | sub <120 | 62/15/23/0/0 | 0.40 | 0.37 | OK |
| `sombra_jump` | 1.52 | -3.6 | -22.2 | -19.0 | 423 | sub <120 | 49/19/30/1/0 | 0.28 | 0.41 | OK |
| `sombra_stomp` | 2.29 | -1.0 | -16.6 | -17.4 | 49 | sub <120 | 98/2/1/0/0 | 0.17 | 0.14 | OK |
| `tell_sombra_charge` | 2.04 | -8.7 | -23.3 | -21.0 | 344 | grave 120-500 | 18/69/14/0/0 | 0.96 | 0.28 | OK |
| `sombra_charge` | 2.18 | -6.9 | -21.4 | -19.0 | 408 | sub <120 | 70/6/19/4/0 | 0.79 | 0.40 | OK |
| `sombra_crash` | 2.79 | -1.3 | -16.1 | -17.0 | 81 | sub <120 | 94/2/4/0/0 | 0.24 | 0.14 | OK |
| `tell_sombra_throw` | 2.27 | -9.5 | -24.4 | -21.0 | 167 | grave 120-500 | 12/84/4/0/0 | 1.14 | 0.37 | OK |
| `sombra_throw` | 1.59 | -5.7 | -25.2 | -21.0 | 691 | grave 120-500 | 0/65/27/6/1 | 0.26 | 0.37 | OK |
| `sombra_orb` | 1.02 | -6.6 | -24.7 | -23.0 | 428 | sub <120 | 44/20/33/2/0 | 0.01 | 0.22 | OK |
| `tell_sombra_floor` | 2.55 | -8.8 | -23.9 | -21.0 | 386 | grave 120-500 | 43/47/6/3/0 | 0.85 | 0.76 | OK |
| `sombra_floor` | 1.89 | -3.5 | -19.1 | -19.0 | 67 | sub <120 | 92/7/1/0/0 | 0.02 | 0.35 | OK |
| `sombra_spikes` | 0.95 | -3.6 | -25.3 | -23.0 | 646 | medio 500-2k | 11/30/53/6/0 | 0.01 | 0.50 | OK |
| `sombra_phase` | 1.89 | -4.6 | -21.8 | -19.0 | 116 | sub <120 | 92/5/4/0/0 | 0.31 | 0.25 | OK |
| `sombra_defeat` | 5.22 | -4.2 | -19.5 | -17.0 | 91 | sub <120 | 86/12/2/0/0 | 1.70 | 0.46 | OK |
| `sombra_shatter` | 1.57 | -4.9 | -23.4 | -19.0 | 1423 | medio 500-2k | 0/0/84/16/0 | 0.14 | 1.01 | OK |
| `tell_anguila` | 1.28 | -5.0 | -24.8 | -21.0 | 1115 | grave 120-500 | 0/50/46/4/0 | 0.46 | 0.24 | OK |
| `anguila_dart` | 0.99 | -2.8 | -24.2 | -21.0 | 1025 | medio 500-2k | 0/29/60/11/0 | 0.16 | 0.15 | OK |
| `tell_draco` | 1.57 | -2.2 | -23.0 | -21.0 | 554 | grave 120-500 | 6/56/36/2/0 | 0.10 | 0.14 | OK |
| `draco_stoop` | 1.81 | -9.3 | -25.6 | -21.0 | 955 | medio 500-2k | 18/12/60/9/0 | 0.59 | 0.42 | OK |
