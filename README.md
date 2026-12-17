# Interfaces multimodales: sensores en Unity

Práctica de Interfaces Inteligentes (ULL). Unity 6000.6.5f1, Input System y URP.

## Contenido

| Escena | Qué hace |
| --- | --- |
| `Assets/Scenes/Sensores.unity` | Muestra todos los sensores del Input System, el GPS y la brújula. El botón **Guardar medida** la añade a `medidas.txt` y la copia al portapapeles. |
| `Assets/Scenes/Personaje.unity` | Personaje controlado con brújula, acelerómetro, GPS y pantalla táctil. |

La APK incluye las dos escenas y un botón para pasar de una a otra.

## Personaje

Se usa [Female Warrior Assassin](https://assetstore.unity.com/packages/3d/characters/female-warrior-assassin-184801). El paquete **no está en el repositorio**, porque la licencia de la Asset Store no permite publicarlo. Para abrir el proyecto:

1. Importar el paquete desde *Package Manager > My Assets* (queda en `Assets/RFA`).
2. Ejecutar **Practica > 1. Crear escenas y configurar proyecto**, que además activa el bucle en las animaciones de carrera e Idle.

El Animator (`Assets/Animation/Personaje.controller`) usa un Blend Tree 2D con `MoveX` y `MoveZ` para Idle y las carreras, y los triggers `Attack`, `Jump`, `Death` y `Revive`. Además de las animaciones de la tabla del enunciado, usa las dos diagonales hacia atrás del paquete.

## Funcionamiento del personaje

- **Norte:** `Input.compass.trueHeading` con `Quaternion.Slerp`, pantalla en `LandscapeLeft`.
- **Movimiento:** velocidad proporcional a la inclinación, con zona muerta de 0,1 y velocidad máxima a partir de 0,5. El personaje se desplaza en sus ejes locales, sin dejar de mirar al norte.
- **Ejes:** con el móvil plano la lectura es (0, 0, -1), así que la inclinación delante/atrás cambia la `y` del sensor, que se usa como `z` del personaje. Los signos se pueden invertir en el Inspector (`invertForward`, `invertSide`).
- **Rango GPS:** latitud 28.4815 a 28.4845, longitud -16.3235 a -16.3200 (aproximado, alrededor de la ESIT). Fuera del rango se detiene y, pasados 5 s, se dispara `Death`; al volver, `Revive`. Hasta tener la primera posición se considera dentro.
- **Attack:** al tocar la pantalla. **Jump:** pico de aceleración vertical mayor que 0,8 g.

## Cómo generar la APK

En Unity: menú **Practica > 3. Generar APK**. Se crea en `Builds/SensoresIFI.apk`.

El menú **Practica > 1. Crear escenas y configurar proyecto** vuelve a generar las dos escenas (sobrescribe los cambios hechos a mano en ellas).

`Active Input Handling` está en *Both*, porque la brújula y el GPS usan la clase `Input` y los sensores el Input System.

## Medidas

Pendiente de tomar con el móvil.

| Sensor | Laboratorio | Jardín de la ESIT |
| --- | --- | --- |
| Accelerometer (g) | | |
| Gyroscope (rad/s) | | |
| GravitySensor (g) | | |
| AttitudeSensor (°) | | |
| LinearAccelerationSensor (g) | | |
| MagneticFieldSensor (µT) | | |
| LightSensor (lux) | | |
| PressureSensor (hPa) | | |
| ProximitySensor (cm) | | |
| HumiditySensor (%) | | |
| AmbientTemperatureSensor (°C) | | |
| StepCounter | | |
| GPS (latitud, longitud, altitud) | | |
| Brújula, norte verdadero (°) | | |
