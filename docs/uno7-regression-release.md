# Regresión automática de BorderBeam con Uno 7

## Alcance y configuración

Candidata local `HorusStudio.DotMotion.BorderBeam.Uno 2.0.0-uno7-test.20261209.1`, Uno.Sdk 7.0.22, Uno.WinUI 7.0.65 y SkiaSharp 4.156.0. Apps consumidoras por NuGet, sin ProjectReference a BorderBeam. Las fuentes de la app de pruebas están en `regression/` (Android) y `regression-ios/` (iOS).

## Controles, scroll y reciclado

27 escenarios: Button, TextBox de una línea, Border, ContentControl, RelativePanel, GridView, Grid, StackPanel vertical/horizontal, VariableSizedWrapGrid, Canvas, texto dentro de Border, Image, Image dentro de Border, Button con imagen, TextBox multilínea, ComboBox, AutoSuggestBox, DatePicker, CalendarDatePicker, TimePicker, Button con TimePickerFlyout, Rectangle, ScrollViewer, ListView, FlipView e ItemsRepeater.

Cada caso se recorre en Light/Dark y Square/Rounded. Se comprueban límites no nulos, una capa por target, alineación de centros con tolerancia de una unidad lógica, conservación del padre, retirada de la capa al deshabilitar y propiedades de pausa/activación. Donde aplica se modifica texto, selección o índice del carousel. Se realiza scroll programático rápido con verificaciones de offset.

ListView recorre 120 datos en posiciones separadas y reemplaza su ItemsSource para detectar texto, radio o efecto heredados. ItemsRepeater recorre 1000 datos con filas alternadas con/sin efecto y radios 0/16, verificando datos, capas y alineación, y exige observar reutilización real y un pico menor a 60 filas realizadas.

Estos son checks de estado y geometría: no certifican contraste visual, apertura de todos los pickers nativos, teclado/IME, accesibilidad, latencia de gestos, GPU/FPS o ausencia de fugas. Un scroll programático no equivale a medir el rendimiento del arrastre con el dedo. El booleano IsAnimating no demuestra por sí solo que se estén presentando frames.

## Consumidor Android Release/AOT

Xiaomi Mi 9T Pro: compilación Release, `RunAOTCompilation=true`, `AndroidEnableProfiledAot=true`, ensamblados embebidos. El APK contiene 101 bibliotecas AOT nativas, incluida DotMotion.BorderBeam.Uno; no es NativeAOT ni AOT completo de todos los métodos.

**Resultado final: PASS — 1047 checks aprobados, 0 fallidos.** ListView: 125 inspecciones de filas y 27 vistas observadas con varios IDs; reemplazo de datos aprobado. ItemsRepeater: 81 comprobaciones de filas, 69 reutilizaciones, pico 12 elementos realizados. La compilación final terminó con 0 errores y 0 avisos.

La primera pasada detectó errores del runner (el Canvas target contado como overlay y bordes internos del template ListView contados como targets). Se corrigieron las selecciones del runner, sin modificar el NuGet. Se conservan ambas pasadas y `regression-runner-notes.txt`.

Evidencia: `regression-android-final-build.log`, `regression-final-install-android.log`, `regression-android-final-runtime.log`, `regression-android-summary.json`, `regression-android-final.png`, `regression-android-aot-proof.json`.

## Consumidor iOS Release/AOT

iPhone 13: Release `ios-arm64`, `UseInterpreter=false`, `MtouchUseLlvm=true`. Compilación, firma, instalación y arranque aprobados. La compilación completa tardó 12 min 54 s.

**Resultado final: PASS — 1047 checks aprobados, 0 fallidos.** El JSON fue descargado del contenedor de la app después de la ejecución. ListView: 125 inspecciones y 27 vistas con múltiples IDs. ItemsRepeater: 81 comprobaciones de filas, 69 reutilizaciones, pico 12.

Se conservaron 2403 avisos de compilación: 2399 IL2121 en código generado por Uno (supresiones de warnings que ya no se usan), 3 IL2104 en ensamblados de Uno y 1 MT4174 del registrador de Uno. No se agregaron supresiones globales para aprobar la prueba. No hubo errores ni excepciones nuevas durante la batería. Estos resultados no prueban que todos los avisos de las dependencias sean inocuos en cualquier app.

Evidencia: `regression-ios-final-build.log`, `regression-install-ios.log`, `regression-ios-runtime.log`, `regression-ios-report.json`, `regression-ios-report-copy.log`, `regression-ios-aot-proof.json`, `regression-ios-warnings.json`.

## Resultado global

Ambos consumidores reales usan el mismo nupkg local adaptado a Uno 7 y aprobaron la regresión automática. La API pública y el renderer compartido no requirieron nuevos cambios después de la migración de dependencias y ciclo de vida. La comprobación visual básica inicial de card/botón/input y vuelta desde Inicio también fue confirmada por el usuario en ambos teléfonos, en la etapa Debug anterior. No se afirma que los 27 controles hayan tenido una nueva revisión visual manual en Release.

La revisión de movimiento reducido del sistema y la validación manual de diálogos/gestos no están incluidas en esta batería. El rendimiento de scroll (FPS/latencia) tampoco se midió: se validaron offsets y coherencia de las capas.

## Procedencia y estado de publicación

`regression-package-provenance.json` confirma la resolución por paquetes en ambas apps. `candidate-package-hashes.json` identifica el nupkg local exacto.

No se publicó ninguna versión, no se actualizaron skills hospedadas ni landing. La candidata sigue requiriendo Uno 7; 1.0.x publicado sigue siendo la línea compilada para Uno 6.7.
