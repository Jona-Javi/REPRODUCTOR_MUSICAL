# Sonora — reproductor y visualizador musical

Aplicación de escritorio para Windows (C# / Windows Forms / .NET Framework 4.7.2) que reproduce archivos MP3/WAV y genera visualizaciones dinámicas en 2D y 3D sincronizadas en tiempo real con la señal de audio, implementando en código propio los algoritmos clásicos de computación gráfica.

## Arquitectura (MVC)

- **Modelo (`Modelos`)**:
  - `AudioPlayerModel` (`ModeloReproductorAudio.cs`): gestiona carga, reproducción, pausa, detención, búsqueda (`Seek`) y control de volumen mediante NAudio (`AudioFileReader` y `WaveOutEvent`), analizando la señal escalada por el volumen activo para que los efectos respondan a la música y al nivel elegido.
  - `AudioAnalyzer` (`AnalizadorAudio.cs`): calcula amplitud RMS, forma de onda en ventana circular (1024 muestras) y FFT radix-2 propia de 2048 muestras con ventana Hann precalculada y salto de 512 muestras.
  - `AudioFrame` (`MarcoAudio.cs`): transporta cada instantánea de análisis hacia la vista.
  - `AlgoritmosGraficos` (`AlgoritmosGraficos.cs`): implementa DDA, Bresenham, Punto Medio (círculos y elipses), Flood Fill iterativo (4 vecinos con `LockBits`/búfer ARGB), Cohen–Sutherland, Sutherland–Hodgman, Bézier (De Casteljau), B-Spline cúbica uniforme, Transformaciones 2D/3D y Proyección en Perspectiva.
- **Controlador (`Controladores`)**:
  - `PlayerController` (`ControladorReproductor.cs`): coordina reproducción, búsqueda, volumen, modo de visualización, paleta y notificación `StateChanged`.
  - `InicioAplicacion` (`InicioAplicacion.cs`): punto de entrada de la aplicación.
- **Vista (`Vistas`)**:
  - `VistaReproductor` (`VistaReproductor.cs` y `VistaReproductor.Designer.cs`): interfaz editable en el Diseñador de Windows Forms con barra de progreso interactiva (clic/arrastre para saltar), tooltips, encabezados dinámicos por modo y atajos de teclado.
  - `VisualizadorGrafico` (`ControlVisualizador.cs`): lienzo con doble búfer que renderiza los 8 modos reactivos y un HUD en vivo (algoritmos activos, medidores de graves/medios/agudos y RMS).

## Modos visuales y técnicas incluidas

1. **Espectro de frecuencias**: 48 bandas logarítmicas suavizadas con retención de picos y reflejo.
2. **Forma de onda**: osciloscopio estabilizado por cruce por cero con envolvente RMS.
3. **Geometría reactiva**: DDA, Bresenham, Punto Medio (círculos y elipses) y Transformaciones 2D (tamaño, posición, orientación y color reactivos) con rasterización rápida sobre búfer de píxeles.
4. **Curva Bézier**: algoritmo de De Casteljau sobre nodos modulados por bandas de frecuencia.
5. **Curva B-Spline**: curva cúbica uniforme reactiva al espectro.
6. **Recorte gráfico**: demostración en vivo de Cohen–Sutherland (segmentos dinámicos) y Sutherland–Hodgman (polígono animado con Transform2D) sobre una ventana de recorte reactiva.
7. **Wireframe 3D**: cubo exterior y octaedro interior con rotación, escala y traslación 3D, proyección en perspectiva, profundidad visual y recorte Cohen–Sutherland.
8. **Flood Fill**: polígono estrella y núcleo rasterizados con Bresenham/Punto Medio y rellenados cada fotograma mediante Flood Fill iterativo de 4 vecinos usando la paleta activa.

Paletas seleccionables: **Aurora**, **Atardecer** y **Monocromo**.

## Atajos de teclado

- `Espacio`: reproducir / pausar
- `1`–`8`: cambiar entre los 8 modos de visualización
- `P`: alternar la paleta de color
- `←` / `→`: retroceder o adelantar 5 segundos

## Requisitos y ejecución

- Windows y .NET Framework 4.7.2.
- Abrir `PROYECTO_REPRODUCTOR_MUSICAL.slnx` en Visual Studio (restaura NAudio 2.2.1 desde NuGet automáticamente) y compilar `PROYECTO_REPRODUCTOR_MUSICAL`.
- El diálogo de apertura detecta automáticamente la carpeta `EJEMPLOS_AUDIOS` con pistas MP3 y WAV de prueba.
