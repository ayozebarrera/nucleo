# Sonidos propios de criaturas y jefes: resumen objetivo

Generado por `tools/audio/synth/analyse_sfx.py`. **Nada de esto se ha escuchado**: son medidas numéricas de los WAV en `Assets/Audio/Sfx/` (44,1 kHz, 16 bits, mono).

Referencia (los 76 one-shots ya existentes): RMS de -35.4 a -8.8 dBFS; máxima parte de energía por encima de 5 kHz 68.3 %.

Comprobaciones por clip: receta sin NaN/inf, pico de muestra ≤ −1 dBFS, duración 0,3–6 s, RMS dentro del rango de referencia, energía >5 kHz no mayor que la del sonido existente más brillante.

| Clip | Dur. (s) | Pico (dBFS) | RMS (dBFS) | LUFS mom. máx | Centroide (Hz) | Banda dominante | sub/grave/medio/pres./agudo (%) | Ataque (s) | Caída a −20 dB (s) | Resultado |
|---|---|---|---|---|---|---|---|---|---|---|
| `tell_murcielago` | 1.19 | -6.0 | -24.8 | -21.0 | 1156 | medio 500-2k | 1/26/58/15/0 | 0.30 | 0.02 | OK |
| `murcielago_swoop` | 1.26 | -9.1 | -26.1 | -21.0 | 1566 | medio 500-2k | 0/10/65/24/1 | 0.46 | 0.32 | OK |
| `tell_escoria` | 1.50 | -8.3 | -24.1 | -21.0 | 648 | grave 120-500 | 32/49/6/11/2 | 0.59 | 0.15 | OK |
| `escoria_hop` | 0.85 | -7.7 | -21.5 | -21.0 | 174 | grave 120-500 | 28/69/2/0/0 | 0.01 | 0.21 | OK |
| `escoria_land` | 1.03 | -3.3 | -21.0 | -19.0 | 321 | sub <120 | 63/28/4/4/1 | 0.01 | 0.31 | OK |
| `escoria_embers` | 1.76 | -7.7 | -28.0 | -26.0 | 576 | sub <120 | 72/1/16/10/0 | 0.49 | 0.84 | OK |
| `centinela_turn` | 1.41 | -10.5 | -24.8 | -23.0 | 250 | sub <120 | 52/35/13/0/0 | 0.12 | 0.61 | OK |
| `tell_centinela` | 1.47 | -10.3 | -24.0 | -21.0 | 161 | sub <120 | 75/20/4/0/0 | 0.53 | 0.27 | OK |
| `centinela_kick` | 1.03 | -2.0 | -18.7 | -19.0 | 114 | sub <120 | 88/8/3/0/0 | 0.12 | 0.16 | OK |
| `centinela_tink` | 0.78 | -1.7 | -21.3 | -21.0 | 633 | medio 500-2k | 1/38/61/1/0 | 0.01 | 0.10 | OK |
| `tell_serpiente` | 1.49 | -8.0 | -25.6 | -21.0 | 1229 | medio 500-2k | 1/0/89/10/0 | 0.77 | 0.12 | OK |
| `serpiente_dive` | 2.02 | -3.8 | -20.7 | -19.0 | 227 | sub <120 | 87/2/8/3/0 | 0.09 | 0.44 | OK |
| `serpiente_sweep` | 1.65 | -8.2 | -23.6 | -19.0 | 875 | medio 500-2k | 0/18/74/7/0 | 0.33 | 0.59 | OK |
| `serpiente_spit` | 0.90 | -4.3 | -22.6 | -21.0 | 591 | grave 120-500 | 1/67/29/3/0 | 0.02 | 0.21 | OK |
| `capataz_raise` | 1.72 | -7.1 | -21.0 | -19.0 | 171 | sub <120 | 52/43/5/0/0 | 0.52 | 0.42 | OK |
| `capataz_slam` | 2.47 | -1.2 | -17.6 | -17.0 | 82 | sub <120 | 90/8/2/0/0 | 0.02 | 0.59 | OK |
| `capataz_shockwave` | 2.17 | -5.3 | -23.6 | -19.0 | 802 | medio 500-2k | 23/17/53/6/0 | 0.41 | 0.66 | OK |
| `capataz_scrape` | 1.46 | -6.5 | -24.1 | -21.0 | 548 | grave 120-500 | 15/46/37/2/0 | 0.41 | 0.40 | OK |
| `capataz_slag_whistle` | 2.07 | -9.6 | -23.9 | -21.0 | 649 | medio 500-2k | 26/3/70/1/0 | 0.69 | 0.61 | OK |
| `capataz_cool` | 3.64 | -6.1 | -24.2 | -19.0 | 1184 | sub <120 | 53/0/19/25/2 | 0.17 | 1.77 | OK |
