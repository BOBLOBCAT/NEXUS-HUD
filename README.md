# NEXUS / RADIAL

Lanzador nativo para Windows 11 (x64), creado con C#, .NET 10 y WPF. Sin Electron, paquetes NuGet externos, servicios remotos ni permisos de administrador para ejecutar el lanzador.

## Primera ejecución

1. Extrae **todo** el ZIP a una carpeta estable, por ejemplo `C:\IA\Proyectos\Nexus-Radial`.
2. Haz doble clic en `INICIAR.cmd`. Si no tienes el SDK de .NET 10, ejecuta `INSTALAR-DOTNET.cmd` (instala el SDK oficial usando winget; puede pedir confirmación o elevación), abre de nuevo el explorador o una terminal y vuelve a ejecutar `INICIAR.cmd`.
3. La primera ejecución compila el código y crea `build\Nexus.Radial.exe`. Las siguientes lanzan ese ejecutable directamente. Si modificas el código, ejecuta `COMPILAR.cmd` antes de abrirlo otra vez. Cierra NEXUS antes de recompilar.

## Uso

- El botón circular aparece encima de la barra de tareas, en la esquina inferior izquierda de la pantalla principal.
- Pulsa el botón: en modo esquina se despliega un abanico de 90° centrado exactamente en el botón. Pulsa una categoría y aparece el anillo exterior con sus aplicaciones. Pulsa una app para lanzarla.
- Clic derecho sobre el botón o el icono de bandeja: configuración, cambio de modo, salir. El modo central abre un círculo completo en medio de la pantalla.
- `Ctrl + Alt + Espacio` abre/cierra si el atajo está disponible. `Esc` cierra, `Tab` cambia de modo y `Backspace` vuelve a las categorías. Clic fuera cierra el menú (consume ese clic).
- Configuración: tres temas, tamaño, opacidad, duración de animación, oscurecimiento y editor JSON de accesos. El programa guarda los ajustes en `%LOCALAPPDATA%\NexusRadial\config.json`.
- El menú se oculta al perder el foco. La ventana flotante queda por encima de las ventanas normales. No se garantiza compatibilidad con pantalla completa exclusiva; cierra el lanzador desde la bandeja antes de jugar si molesta.

## Accesos personalizados

El programa busca las aplicaciones instaladas mediante `Get-StartApps`. No instala programas ni inicia servicios como Docker o n8n por su cuenta. Si una aplicación no se encuentra, utiliza el fallback indicado (si existe) o muestra un aviso. Para actualizar el catálogo, usa «Detectar aplicaciones» en la bandeja.

Ejemplo de acceso:

```json
{"name":"Mi proyecto","kind":"path","target":"C:\\IA\\Proyectos"}
```

Tipos:
- `start`: nombre exacto de `Get-StartApps` o AppID. `fallback` opcional.
- `path`: carpeta o archivo existente.
- `url`: URL o protocolo registrado por Windows.
- `exe`: ejecutable accesible por PATH o ruta completa; `arguments` opcional.

Las seis categorías iniciales incluyen servicios locales y aplicaciones frecuentes. Puedes modificar los puertos o rutas. Los servicios locales deben estar ejecutándose para que se abran correctamente. El menú admite de 1 a 8 categorías y de 1 a 8 accesos por categoría. Para máxima legibilidad en modo esquina, se recomiendan 6 categorías y 4–5 aplicaciones por grupo.

## Inicio automático (opcional)

Después de compilar, desde PowerShell en la carpeta del proyecto:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\INICIO-AUTOMATICO.ps1
```

Crea un acceso directo en tu carpeta Inicio de Windows (no modifica la política global). Para quitarlo:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\INICIO-AUTOMATICO.ps1 -Remove
```

## Alcance de esta versión

El motor de dibujo utiliza geometrías y gráficos vectoriales WPF. Solo suscribe el renderizado por fotograma durante las transiciones; no hay bucles de animación en reposo. Iconos vectoriales propios por categoría, no los logotipos oficiales de todas las apps. No incluye aún arrastre, auto-ocultación en juegos, selección de monitor, editor visual de accesos ni mediciones de consumo verificadas. No se fuerza una GPU concreta. La ventana transparente WPF puede renderizar por software en algunos sistemas.

Esta entrega contiene código fuente y scripts de compilación, no un ejecutable precompilado. La prueba de compilación y ejecución real necesita Windows y .NET 10. En caso de error, copia el mensaje de la consola.
