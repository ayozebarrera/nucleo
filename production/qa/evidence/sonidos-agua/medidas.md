# Sonidos propios de criaturas y jefes: resumen objetivo

Generado por `tools/audio/synth/analyse_sfx.py`. **Nada de esto se ha escuchado**: son medidas numéricas de los WAV en `Assets/Audio/Sfx/` (44,1 kHz, 16 bits, mono).

Referencia (los 142 one-shots ya existentes): RMS de -35.4 a -8.8 dBFS; máxima parte de energía por encima de 5 kHz 68.3 %.

Comprobaciones por clip: receta sin NaN/inf, pico de muestra ≤ −1 dBFS, duración 0,3–6 s, RMS dentro del rango de referencia, energía >5 kHz no mayor que la del sonido existente más brillante.

| Clip | Dur. (s) | Pico (dBFS) | RMS (dBFS) | LUFS mom. máx | Centroide (Hz) | Banda dominante | sub/grave/medio/pres./agudo (%) | Ataque (s) | Caída a −20 dB (s) | Resultado |
|---|---|---|---|---|---|---|---|---|---|---|
| `cangrejo_step_1` | 0.67 | -4.8 | -26.2 | -26.0 | 662 | medio 500-2k | 1/35/62/2/0 | 0.01 | 0.06 | OK |
| `cangrejo_step_2` | 0.67 | -4.4 | -25.9 | -26.0 | 772 | medio 500-2k | 1/32/65/2/0 | 0.01 | 0.04 | OK |
| `cangrejo_step_3` | 0.70 | -4.6 | -26.3 | -26.0 | 792 | medio 500-2k | 1/32/66/2/0 | 0.01 | 0.04 | OK |
| `tell_cangrejo` | 0.95 | -1.8 | -23.5 | -21.0 | 892 | medio 500-2k | 4/20/69/7/0 | 0.35 | 0.03 | OK |
| `cangrejo_pinch` | 0.80 | -1.0 | -21.9 | -19.6 | 1408 | medio 500-2k | 6/27/40/26/2 | 0.09 | 0.16 | OK |
| `cangrejo_shell` | 0.84 | -1.0 | -20.0 | -19.0 | 291 | grave 120-500 | 13/82/5/0/0 | 0.01 | 0.18 | OK |
| `cangrejo_hit` | 0.78 | -1.9 | -19.3 | -19.0 | 201 | grave 120-500 | 18/80/2/0/0 | 0.01 | 0.08 | OK |
| `cangrejo_defeat` | 1.60 | -6.9 | -24.4 | -19.0 | 1284 | medio 500-2k | 15/25/36/19/5 | 0.01 | 0.85 | OK |
| `tell_medusa` | 1.51 | -10.8 | -24.6 | -21.0 | 439 | grave 120-500 | 0/77/23/0/0 | 0.47 | 0.44 | OK |
| `medusa_discharge` | 1.29 | -4.1 | -21.5 | -19.0 | 373 | medio 500-2k | 43/14/43/1/0 | 0.03 | 0.53 | OK |
| `medusa_hit` | 0.91 | -3.3 | -20.1 | -19.0 | 200 | grave 120-500 | 5/92/3/0/0 | 0.02 | 0.27 | OK |
| `medusa_defeat` | 1.62 | -7.1 | -22.5 | -19.0 | 333 | grave 120-500 | 9/70/20/0/0 | 0.21 | 0.64 | OK |
| `raices_open` | 1.94 | -14.6 | -30.6 | -26.0 | 331 | grave 120-500 | 0/98/2/0/0 | 0.24 | 0.96 | OK |
| `raices_select` | 0.56 | -14.4 | -27.2 | -28.0 | 600 | medio 500-2k | 0/2/97/1/0 | 0.01 | 0.22 | OK |
| `raices_sink` | 2.74 | -6.5 | -20.8 | -21.0 | 66 | sub <120 | 94/6/0/0/0 | 0.10 | 0.14 | OK |
| `raices_wake` | 3.19 | -10.9 | -24.5 | -21.0 | 251 | grave 120-500 | 30/57/13/0/0 | 1.20 | 1.12 | OK |
