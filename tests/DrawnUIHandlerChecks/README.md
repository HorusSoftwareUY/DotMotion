# Regresión de notificaciones tardías de DrawnUI

Prueba portable del adaptador real de DotMotion cuando su handler ya está desconectado. Reproduce el cierre `VirtualView cannot be null here` observado en el Xiaomi: tanto UpdateValue como un Drain ya encolado deben ignorar la notificación.

Compila el archivo real del adaptador y usa un stub de canvas solamente para la rama desconectada; no carga un renderer nativo ni reemplaza las pruebas físicas. Con el código anterior fallan los tres casos; con el acceso nullable del IElementHandler pasan.

Ejecutar `dotnet run --project tests/DrawnUIHandlerChecks`. La reflexión para invocar Drain pertenece únicamente a esta prueba, no al paquete.
