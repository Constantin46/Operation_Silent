# Operación Silencio

Prototipo de sigilo 2D para Windows x64, de Constantin. Atraviesa el patio y el almacén, apaga la cámara y extrae los documentos. Sin combate.

**Estado:** proyecto fuente para Unity 6.3, pendiente de importación, Play y compilación en un equipo con el editor. Los recursos de prueba son provisionales y no constituyen la entrega de clase.

## Abrir y jugar

1. Instala Unity 6.3 LTS (6000.3.x, referencia 6000.3.0f1) desde Unity Hub. En Windows necesitas el soporte de compilación de escritorio de Windows. La primera importación requiere conexión para resolver los paquetes.
2. En Unity Hub añade la raíz donde están `Assets`, `Packages` y `ProjectSettings`. No crees otro proyecto dentro. Si usas un parche más nuevo de 6000.3, Unity actualizará la versión al abrir.
3. Espera a que termine la importación. Abre `Assets/_Project/Scenes/MainMenu.unity` y pulsa Play. La vista Game se monta al ejecutar. Antes de Play, los niveles muestran su esquema con Gizmos activados.
4. Pulsa **Jugar**, elige si quieres contrarreloj y pulsa **Comenzar**. Puedes elegir 16:9 en Game. El menú usa el ratón.

| Entrada | Acción |
|---|---|
| WASD o flechas | Movimiento en ocho direcciones |
| E | Usar el objeto más cercano, entrar o salir de un escondite |
| Esc | Pausar, reanudar o volver de opciones |
| Ratón | Botones, volumen y elección de modo |

El agente es turquesa. En el plano, el cuadrado blanco es tu posición, el amarillo es el objeto y el verde es la salida. Los armarios azules permiten esconderse, las radios violetas distraen al guardia asociado. El panel del centro de control corta la señal y desbloquea el paso. La exposición se pierde cuando ningún vigilante te ve. Un segundo seguido a la vista provoca derrota.

## Compilar

Con Unity abierto selecciona **Silencio > Comprobar proyecto** y después **Silencio > Compilar Windows x64**. También puedes cerrar el editor y ejecutar desde PowerShell en la raíz:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\Compilar.ps1
```

Si tu editor no está en la ruta habitual de Unity Hub, añade `-Unity "D:\Unity\6000.3.0f1\Editor\Unity.exe"`. La salida es `Builds/Windows/OperacionSilencio.exe`. Para distribuirlo, comprime toda la carpeta Windows, incluidos los datos y DLL. Si falla, revisa `Compilacion.log` y el primer error de la consola.

## Estructura

| Ruta | Contenido |
|---|---|
| `Assets/_Project/Scenes` | MainMenu, Level1_Patio, Level2_Almacen y Level3_CentroControl en ese orden |
| `Settings/Levels` | Un JSON por nivel: muros, puertas, puestos, ángulos, rutas, radios y límite |
| `Settings` y `Art` | Recursos del pipeline URP 2D y shader sin iluminación |
| `Scripts/Core` | Creación de la escena, intento, progreso y récords |
| `Scripts/Actors` | Movimiento, patrullas y visión recortada con rayos |
| `Scripts/Devices` | Interactuables y requisitos de cada dispositivo |
| `Scripts/Presentation` | Interfaz, gráficos y sonidos de prueba |
| `Prefabs`, `UI`, `Audio` | Carpetas reservadas para los recursos definitivos |
| `Tests`, `Editor` | Recorrido de prueba y compilación |
| `Tools`, `Docs` en la raíz | Pruebas independientes, herramientas, GDD y seguimiento |

El objeto Operacion de cada escena contiene la referencia al shader y, en los niveles, al JSON. El contenido jugable se instancia al empezar la escena. El movimiento usa el Input System y la interfaz usa IMGUI. La configuración admite ambos sistemas de entrada. Las capas 8 a 11 corresponden a sólidos, jugador, guardias y dispositivos. Solo el audio sobrevive al cambio de escena. Se guardan ajustes, tiempos y retos en PlayerPrefs.

## Sustituir recursos antes de la entrega

Los elementos visuales y sonidos de esta versión están generados por código con ayuda de IA. Sustitúyelos por recursos propios o de terceros permitidos, incluida la presentación de los menús, y actualiza los créditos y el GDD. No se han importado tus packs locales.

- Iconos: sprites individuales en `Assets/_Project/Resources/Arte/`, con pivote central y sin extensión en la clave: `player`, `guard`, `camera`, `hide`, `radio`, `card`, `docs`, `switch`, `off`, `exit` y `open`. Usa igual escala para variantes de un mismo objeto.
- Audio: en `Assets/_Project/Resources/Sonido/` se buscan los clips `Fondo`, `Click`, `Hide`, `Radio`, `Collect`, `Switch`, `Alert`, `Clear`, `Lose` y `Locked`. La música se reproduce en bucle.
- Sustituye también el suelo y el mobiliario de FieldArt y el diseño de ConsoleUI. Retira los generadores de prueba cuando esté todo reemplazado. Registra autor, licencia y origen de cada pack.

## Verificación

**Silencio > Probar recorrido en Play**, con el editor fuera de Play, abre el menú y ejecuta comprobaciones sobre las cuatro escenas. Guarda primero tus escenas. La prueba usa claves temporales, no las marcas del jugador. Comprueba visión directa, obstáculos, pausa, radio, escondite, objeto, interruptor, derrota, recarga y fin. Invoca componentes directamente; no simula pulsaciones ni valida el aspecto de la pantalla.

Con Python 3, desde la raíz:

```powershell
python -B Tools/verificar.py
python -B Tools/recorridos.py
```

El primer script revisa referencias, geometría, accesibilidad y rutas de los guardias. El segundo aproxima el movimiento y la visión a 30 Hz con trayectos de ejemplo. Cada resultado indica si se completó el nivel, el tiempo en segundos y la mayor exposición continua. No son pruebas físicas en Unity. `Tools/Pruebas.cs` contiene las comprobaciones de lógica C# externas al proyecto.

### Lista manual para el editor y Windows

- [ ] Consola sin errores ni avisos nuevos, texto español legible y ningún material rosa.
- [ ] Jugar, misión, opciones, créditos, salida y navegación con ratón.
- [ ] Movimiento sin acelerar en diagonal, sin atravesar paredes y sin inercia.
- [ ] Visión bloqueada por muros; comprobar el reinicio de la barra y un segundo hasta perder.
- [ ] Radio ocupada hasta el regreso, escondite con E y objeto más cercano seleccionado.
- [ ] Puerta cerrada sin tarjeta, panel antes de documentos y victoria en extracción.
- [ ] Reintentar tras perder, reiniciar desde pausa y volver al menú sin arrastrar estado.
- [ ] Pausa real, música y efectos independientes al cambiar de escena y reabrir el juego.
- [ ] Récords, retos, estadísticas, contrarreloj agotado y modo sin límite.
- [ ] Probar la carpeta de la build en Windows fuera del editor y cronometrar una primera partida.
