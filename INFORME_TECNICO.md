# Informe técnico — Sonora: reproductor musical y visualizador

## 1. Descripción

Sonora es una aplicación multimedia de escritorio en C# que reproduce pistas MP3 y WAV y transforma la señal digital de audio en visualizaciones dinámicas en 2D y 3D en tiempo real. La salida visual combina análisis temporal, análisis espectral y los algoritmos clásicos de computación gráfica implementados en código propio.

## 2. Objetivo

Integrar reproducción y procesamiento de señales de audio (amplitud RMS y espectro por FFT) con algoritmos de discretización, relleno, curvas paramétricas, recorte, transformaciones geométricas 2D/3D y proyección en perspectiva dentro de una interfaz interactiva.

## 3. Arquitectura (MVC)

La aplicación está organizada bajo el patrón Modelo–Vista–Controlador:

- **Modelo (`Modelos`)**:
  - `AudioPlayerModel` (`ModeloReproductorAudio.cs`): administra carga, reproducción, pausa, detención, búsqueda (`Seek`) y control de volumen mediante NAudio.
  - `AudioAnalyzer` (`AnalizadorAudio.cs`): procesa muestras mono para calcular amplitud RMS, forma de onda y espectro FFT.
  - `AudioFrame` (`MarcoAudio.cs`): encapsula cada instantánea del análisis de audio.
  - `AlgoritmosGraficos` (`AlgoritmosGraficos.cs`): concentra todas las rutinas matemáticas y raster de computación gráfica implementadas en código propio.
- **Controlador (`Controladores`)**:
  - `PlayerController` (`ControladorReproductor.cs`): coordina los comandos de reproducción, búsqueda, volumen, modo de visualización y paleta, notificando cambios mediante `StateChanged`.
  - `InicioAplicacion` (`InicioAplicacion.cs`): punto de entrada que inicializa `VistaReproductor`.
- **Vista (`Vistas`)**:
  - `VistaReproductor` (`VistaReproductor.cs` y `VistaReproductor.Designer.cs`): formulario principal editable desde el Diseñador de Windows Forms.
  - `VisualizadorGrafico` (`ControlVisualizador.cs`): control gráfico personalizado con doble búfer que renderiza los 8 modos visuales y el HUD de telemetría en vivo.

## 4. Procesamiento de audio

NAudio (`AudioFileReader` y `WaveOutEvent`) decodifica archivos MP3 y WAV. Un proveedor intermedio (`AnalyzingSampleProvider`) aplica el volumen seleccionado y captura una copia mono **post-volumen** de la señal reproducida, de modo que la amplitud, el espectro y todos los efectos visuales respondan proporcionalmente tanto a la música como al volumen configurado (quedando en reposo al bajar a `0%`).

`AudioAnalyzer` mantiene una ventana circular de 1024 muestras para la forma de onda y ejecuta una **FFT radix-2 propia de 2048 muestras** con ventana Hann y permutación bit-reversal precalculadas, salto (`HopSize`) de 512 muestras y cálculo de amplitud RMS. Las magnitudes espectrales alimentan 48 bandas logarítmicas suavizadas con ataque rápido y caída progresiva.

## 5. Algoritmos gráficos implementados

| Técnica | Implementación (`AlgoritmosGraficos.cs`) | Uso dinámico en la aplicación |
|---|---|---|
| DDA | Generación incremental de segmentos (`DdaLine`) | Rayos radiales pares del modo Geometría reactiva |
| Bresenham | Rasterización entera de segmentos (`BresenhamLine`) | Rayos impares, polígonos en Geometría y contornos en Flood Fill |
| Punto medio (circunferencias) | Simetría de ocho octantes (`MidpointCircle`) | Anillos concéntricos en Geometría y núcleo en Flood Fill |
| Punto medio (elipses) | Regiones 1 y 2 con simetría (`MidpointEllipse`) | Elipses reactivas a medios y agudos en Geometría |
| Flood Fill | Relleno iterativo de 4 vecinos por líneas de escaneo (`FloodFill` / `FloodFillBuffer`) | Relleno en tiempo real cada fotograma del modo Flood Fill con colores de la paleta activa |
| Cohen–Sutherland | Recorte por códigos de región (`CohenSutherlandClip`) | Segmentos dinámicos en Recorte gráfico, rayos en Geometría y aristas en Wireframe 3D |
| Sutherland–Hodgman | Recorte secuencial contra los 4 bordes (`SutherlandHodgmanClip`) | Polígono estrella animado en vivo dentro de la ventana de Recorte gráfico |
| Curva Bézier | Algoritmo de De Casteljau (`Bezier`) | Modo Curva Bézier con 6 nodos modulados por bandas FFT |
| Curva B-Spline | Base cúbica uniforme (`BSpline`) | Modo Curva B-Spline con 7 nodos modulados por bandas FFT |
| Transformaciones 2D | Traslación, escala y rotación (`Transform2D`) | Polígonos en Geometría, Recorte gráfico y Flood Fill (incluyendo color reactivo) |
| Transformaciones 3D | Rotación en X/Y/Z, escala y traslación (`Transform3D`) | Cubo exterior y octaedro interior contrarrotando en Wireframe 3D |
| Proyección en perspectiva | División por profundidad de cámara (`PerspectiveProject`) | Renderizado tridimensional con pistas de profundidad en Wireframe 3D |

## 6. Requisitos funcionales cubiertos

- Cargar y reproducir archivos MP3/WAV, pausar, detener, saltar a cualquier instante desde la barra de progreso y controlar el volumen.
- Obtener amplitud RMS y espectro de frecuencias real desde las muestras reproducidas.
- Mostrar forma de onda estabilizada y espectro de 48 bandas logarítmicas con retención de picos.
- Modificar tamaño (escala), posición (traslación), orientación (rotación suave acumulada) y color de las figuras según graves, medios y agudos.
- Demostrar en tiempo real recorte gráfico, curvas paramétricas, relleno Flood Fill y modelo Wireframe 3D en perspectiva.
- Personalizar entre 8 modos visuales y 3 paletas cromáticas (`Aurora`, `Atardecer` y `Monocromo`), con atajos de teclado (`Espacio`, `1`–`8`, `P`, `←`/`→`).

## 7. Plataforma y dependencias

- C#, Windows Forms y .NET Framework 4.7.2.
- NAudio 2.2.1 para decodificación y reproducción de audio.
- `System.Drawing` para presentar los resultados en pantalla; todos los algoritmos gráficos y la FFT están implementados en código propio sin motores gráficos ni visualizadores preconstruidos.

## 8. Secuencia sugerida para la sustentación

1. Abrir una pista MP3 o WAV desde `EJEMPLOS_AUDIOS`, probar reproducir, pausar, buscar en la barra de progreso, variar el volumen (mostrando cómo la intensidad visual responde al nivel de volumen y queda en reposo en `0%`) y detener.
2. Mostrar **Espectro de frecuencias** (`1`) y **Forma de onda** (`2`) junto con los medidores de graves/medios/agudos y RMS del HUD.
3. Cambiar a **Geometría reactiva** (`3`) y señalar DDA, Bresenham, Punto Medio y Transformaciones 2D (posición, escala, rotación y color).
4. Recorrer **Curva Bézier** (`4`), **Curva B-Spline** (`5`), **Recorte gráfico** (`6`), **Wireframe 3D** (`7`) y **Flood Fill** (`8`), alternando paletas con `P`.
5. Explicar la arquitectura MVC y mostrar `AnalizadorAudio.cs` (FFT radix-2) y `AlgoritmosGraficos.cs` en el código fuente.
