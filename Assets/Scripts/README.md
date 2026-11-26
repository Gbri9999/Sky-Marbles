# Código de Sky Marbles

- `Core`: navegación entre escenas y utilidades generales.
- `Gameplay`: jugador, cámara, generación de plataformas, eventos y partes de GameManager.
- `StoryMode`: datos de mundos y niveles, selección, progreso, compra y victoria.
- `UI`: menús, pausa, controles y presentación compartida.
- `Enemies`: enemigos, configuración, aparición y proyectiles.
- `Progression`: monedas, tienda y persistencia.
- `Powers`: poderes y acompañantes.
- `Locker`: selección y arrastre de personajes y amuletos.
- `Audio`: configuración y reproducción de audio.

## Progresión de historia

El mundo 1 es gratuito. Cada WorldData posterior debe referenciar su `previousWorld`.
Comprar un mundo requiere poseer y completar todos los niveles del mundo anterior,
además de tener las monedas necesarias. Los huecos de niveles pendientes impiden
considerar terminado un mundo. Comprar y entrar son acciones independientes.

`LevelProgressSystem.CanEnter` comprueba propiedad, pertenencia del nivel al mundo
y finalización de todos los niveles previos. Esta comprobación se usa tanto en la
selección como al cargar StoryMode. La victoria guarda el progreso inmediatamente.

La interfaz reutiliza los botones, imágenes, textos, fuentes y paneles de las escenas.
Los cambios de estructura de scripts deben mover siempre también sus archivos `.meta`
para conservar los enlaces de Unity.
