# BorderBeam: candidata de compatibilidad con Uno 7

Fecha: 2026-12-09. Cambio aislado, sin publicación ni cambios de MAUI/Buttons.

## Resultado

La candidata local `HorusStudio.DotMotion.BorderBeam.Uno` `2.0.0-uno7-test.20261209.1` compila y arranca en Xiaomi Mi 9T Pro e iPhone 13. El usuario confirmó en ambos la animación de card y botón, la respuesta del botón, el contorno completo al escribir y la reanudación al volver desde Inicio. Esto es una validación inicial Debug, no una certificación completa de controles, accesibilidad, Release/AOT o rendimiento.

El NuGet público 1.0.1, sin recompilar, había fallado al abrir en los dos dispositivos por referencias antiguas a `Uno.UI.Toolkit`/`Uno`. La compilación de esas apps sí había pasado. Las dos ejecuciones quedan separadas en los registros para no confundir resultados.

## Cambios de biblioteca

- Uno.Sdk 7.0.22; Uno.WinUI y Graphics2DSK 7.0.65; SkiaSharp 4.156.0.
- Biblioteca construida con Uno.Sdk y feature Skia; referencias antiguas Runtime.Skia retiradas.
- Eventos de segundo plano/primer plano trasladados de Application a CoreApplication, incluyendo retirada de suscripciones al desmontar.
- API de propiedades, colores, geometría y lógica compartida de dibujo conservadas.
- Quickstart, README Uno y skill advierten sobre compatibilidad por versión mayor.
- La numeración 2.0.0-uno7-test es provisional y local; no crea ni publica una versión estable.

## Pruebas realizadas

| Comprobación | Resultado |
| --- | --- |
| NuGet local empaquetado en Release para Android/iOS | OK |
| Apps consumidoras por PackageReference, sin ProjectReference a la biblioteca | OK |
| Compilación Android Debug / APK firmado | OK, 0 errores / 0 avisos |
| Compilación iOS Debug / firma de dispositivo | OK; avisos de dependencias HotDesign y registrador Uno |
| Instalación y arranque en los dos teléfonos | OK |
| Card y botón animados, interacción y foco del input | Confirmado por usuario en ambos |
| Salir a Inicio y volver | Confirmado por usuario en ambos |
| Comprobaciones existentes DotMotionChecks | 22/22 PASS; núcleo compartido, no sustituye pruebas del adaptador Uno |
| git diff --check | OK |

En Debug aparecen avisos de conexión a DevServer/HotDesign porque no hay servidor de desarrollo; no reaparecieron las excepciones de inicialización de BorderBeam que cerraban 1.0.1.

## Compatibilidad y pendientes antes de publicar

- La versión pública 1.0.x permanece para Uno 6.7; esta candidata requiere Uno 7. No se promete compatibilidad binaria con ambas versiones mayores.
- La adaptación es de BorderBeam Uno. Buttons y los conectores MAUI no fueron migrados ni publicados.
- Regresión automática de 27 escenarios, scroll/reciclado/carousel por índice, activación/desactivación y retirada de overlays completada en ambos Release/AOT. Quedan fuera de esa batería el movimiento reducido del sistema, revisión manual completa y mediciones de rendimiento; ver informe de regresión.
- Consumidores Release/AOT Android e iOS ejecutados: 1047/1047 checks en cada teléfono. Ver `uno7-regression-release.md` para alcance y avisos de dependencias.
- Revisar el cambio y decidir la versión estable, documentación pública y estrategia de soporte de Uno 6 antes de crear una publicación.
- No actualizar todavía landing, skill hospedada ni NuGet.org como si Uno 7 ya estuviera publicado.

## Evidencia local

Carpeta de esta ejecución: `work/uno7-borderbeam-20261209` en el workspace del chat.

- Fallo público: `build-android.log`, `build-ios.log`, `android-startup.log`, `launch-ios.log`.
- Candidata: `library-pack.log`, `candidate-android.log`, `candidate-ios.log`, `candidate-install-android.log`, `candidate-install-ios.log`, `candidate-launch-ios.log`, `candidate-android-startup.log`.
- Procedencia: `candidate-package-hashes.json` y `candidate-resolved-versions.json`.
- Android: `candidate-android.png` muestra los tres controles con el efecto.
- El nupkg probado se conserva en `packages/`; la documentación de la rama fue ampliada después del empaquetado inicial, sin nuevos cambios en el código de dibujo.

Guías oficiales utilizadas:
- https://platform.uno/docs/articles/migrating-to-uno-7.html
- https://platform.uno/docs/articles/migrating-to-uno-7/libraries.html
- https://platform.uno/docs/articles/migrating-to-uno-7/app-startup.html
