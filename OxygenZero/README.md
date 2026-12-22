# Oxygen Zero 2.0

Aventura de exploración, combate y reparación en Unity 2D para un jugador. La baliza de una colonia evacuada sigue pidiendo ayuda. Recupera los cinco sistemas del cohete y envía la respuesta desde órbita.

## Jugar

En macOS abre **Oxygen Zero.app** dentro de **Builds/macOS**. En Windows descomprime el ZIP completo y abre **Oxygen Zero.exe** dentro de la carpeta Windows. Mantén junto al ejecutable las carpetas de datos y bibliotecas. El APK de evaluación está preparado para Android 8 o posterior, ARM64 y orientación horizontal.

Para editar, añade la carpeta **OxygenZero** a Unity Hub con Unity **6000.3.16f1**. Si has descargado el ZIP de código, descomprímelo antes. Abre **Assets/Scenes/Inicio.unity** o usa **Oxygen Zero → Abrir Inicio** y pulsa Play. Las escenas, los prefabs, las imágenes y los ajustes ya están guardados. Las dependencias se incluyen en el editor de esa versión.

## Primera salida

1. Desde la bahía, sigue las rodadas hacia la derecha. Recoge cuatro unidades de chatarra y dos circuitos por el camino. La celda está en **X 106, Y 132**. El traje dispara al enemigo visible más cercano. Usa Espacio para esquivar.
2. Vuelve al círculo turquesa de la base. Los materiales pasan al almacén de forma automática. Acércate al buggy averiado y pulsa **F**. Empareja tres cables, pulsa **Arrancar** y sube. También puedes iniciar la reparación desde el taller.
3. Sigue el tendido hacia el norte y gira al oeste para visitar el generador. El minimapa resalta un objetivo recomendado. El orden de las reparaciones es libre. El motor queda bloqueado hasta derrotar a la reina al norte del taller de toberas.
4. Usa **E** junto al banco. Cuando completes la reparación, carga la pieza y vuelve a la bahía de la base en **72, 132**. Puedes transportar una sola pieza, tanto a pie como en el buggy. Pulsa **E** para instalarla. Con los cinco sistemas en línea, confirma el despegue.

## Controles

| Acción | Ordenador | Pantalla táctil |
| --- | --- | --- |
| Moverse en cuatro direcciones | WASD o flechas | Cruceta |
| Usar, cargar, instalar o recargar | E | Acción |
| Reparar el buggy, subir o bajar | F | Reparar, Subir o Bajar |
| Esquivar o activar el turbo instalado | Espacio | Esquiva o Turbo |
| Abrir el taller en la base | T | Taller |
| Elegir una ventaja | 1, 2, 3 o clic | Tocar una carta |
| Mapa e inventario | M e I | Mapa y Carga |
| Pausar o cerrar | Esc | II o × |
| Elegir un control | Clic o Tab e Intro | Toque |
| Confirmar un instrumento | Espacio o botón | Botón del instrumento |

## Cinco piezas

| Módulo | Coordenadas | Reparación |
| --- | --- | --- |
| Generador | 40, 56 | Une seis cables por color y símbolo. Puedes arrastrar o elegir los dos extremos. |
| Depósito | 135, 208 | Gira las tuberías de la cuadrícula 4 × 4 hasta conectar entrada y salida. Presuriza al ver el flujo continuo. |
| Navegación | 252, 46 | Esquiva los asteroides durante 20 segundos con A y D, flechas o arrastre. Tras tres impactos puedes reintentarlo. |
| Antena | 344, 98 | Repite tres secuencias de luces y tonos, de tres a cinco pasos. Usa los botones o los números 1 a 4. |
| Motor | 300, 202 | Tras vencer a la reina, sincroniza cinco impulsos en la zona verde. La aguja acelera. Los fallos conservan los aciertos. |

## Supervivencia y progreso

El traje empieza con **cinco minutos de oxígeno y 100 puntos de vida**. Los enemigos se detienen mientras reparas o consultas un registro, aunque el aire sigue bajando fuera del refugio. El mapa, las cartas, la pausa y el inventario detienen la simulación. S1, S2 y S3 ofrecen refugio. La boquilla tarda cuatro segundos en rellenar el depósito. Al volver a la base recuperas la salud y el aire.

Los rastreros te persiguen, los escupidores atacan a distancia y los arietes anuncian su carga con una línea. La reina dispara en abanico y pasa a disparos en círculo a media vida. Los enemigos comunes reaparecen lejos del jugador. La reina permanece derrotada. Cada nivel ofrece tres ventajas aleatorias que duran hasta el regreso o el rescate.

El vehículo evita la ralentización de la sal. Se desplaza a 9 casillas por segundo frente a las 3,6 del traje. La batería se consume al conducir y se recarga en los refugios. Para disparar desde el vehículo instala la torreta. Si lo dejas lejos, usa **Traer buggy** en el taller de la base.

El taller ofrece nueve mejoras permanentes. Usa la chatarra, los cristales y los circuitos del almacén. En el exterior los contadores muestran la mochila. En la base muestran las reservas. El inventario permite comparar ambos grupos.

## Guardado

Si te quedas sin salud o sin aire vuelves a la base. Conservas la mitad de los materiales de la mochila, redondeada hacia abajo, y todo el almacén. Mantienes la celda, las mejoras, los descubrimientos y las reparaciones. Una pieza en tránsito regresa a su banco lista para cargar.

El guardado automático usa **oxygen-v2.json** y una copia de respaldo en el directorio de datos persistentes de Unity. La versión anterior conserva su archivo independiente. Al continuar empiezas en la base con la mochila depositada y la pieza en tránsito de vuelta en su banco. Después de los créditos puedes continuar o repetir el despegue.

## Organización del proyecto

- **Assets/Scenes** contiene Inicio y Mundo. La cámara ortográfica abarca 32 × 18 casillas en 16:9.
- **Assets/Prefabs** contiene los cinco bancos, el puesto de recarga y los seis paneles. En **Assets/Art/Pieza0–5** se configuran iconos, textos y referencias.
- **Assets/Scripts/Planet.cs** contiene coordenadas, pasos y trazado. El mundo ocupa 384 × 256 casillas. Se emplean dos Tilemaps de terreno y una capa de colisión compuesta. Las vallas y las formaciones bloquean el paso, mientras que las marcas y los restos pequeños son decorativos.
- **Expedition.cs** y **Simulation.cs** gobiernan el estado, el reloj y el guardado. **Combat.cs** gestiona la fauna, el buggy, las ventajas y los recursos. **Workshop.cs** define los precios y las mejoras. **Repairs.cs** contiene las reglas. **Instruments.cs** dibuja las máquinas. La interfaz comparte un Canvas uGUI y adapta los controles al área segura.
- **Assets/Editor/WorldBuilder.cs** permite reproducir las escenas desde los datos de diseño. **Regenerar escenas y prefabs** sobrescribe las escenas y recursos generados. Guarda una copia de cualquier edición manual antes de usarlo. Para jugar o compilar basta con abrir las escenas existentes.
- **Oxygen Zero → Compilar** ofrece macOS, Windows x64 y Android. Para recompilar cada destino hace falta su módulo de Unity Hub. En este Mac el soporte de Windows Mono se usó de forma temporal. Android utiliza IL2CPP, ARM64, el JDK, el SDK y el NDK de Unity.

## Referencias y pruebas

Del material de EVI se adaptaron los patrones de ScriptableObject de Week0, movimiento físico y triggers de Week1 y Week7_8, navegación entre escenas de week4_UI, lectura táctil de Week9 y gestión de AudioSource de Week11. Los ejemplos originales permanecen intactos. Se ha empleado física 2D y control cardinal para la cámara cenital.

**Oxygen Zero → Pruebas → Reglas y rutas** comprueba el oxígeno, los límites de los instrumentos, la carga única, la recuperación del guardado y la accesibilidad de los hitos. Usa una partida temporal aislada. El archivo **Verificacion.txt** recoge los resultados de esta entrega y sus límites. **Arte.md** documenta los gráficos, los recursos de origen y las instrucciones de generación. **Capturas** contiene imágenes reales de la ejecución de desarrollo.

Diseño original de Anass Lambaraa para Entretenimiento y Videojuegos. Implementación asistida con Codex.
