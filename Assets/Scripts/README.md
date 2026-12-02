# Laboratorio de redes

Abre `Assets/Scenes/SampleScene.unity` y pulsa **Play**.

## Partida por red local

El panel **Jugadores en red local** aparece abajo a la derecha. En un equipo pulsa **Crear partida LAN** y comparte la IP local que muestra; en los demás equipos escribe esa IP y pulsa **Unirse**. Todos deben estar en la misma red y abrir la misma escena. Cada jugador recibe un avatar con el modelo PlayerArmature, cámara y control propios; Netcode sincroniza su posición y rotación directamente por LAN.

Si el prefab de red se debe regenerar, usa **Laboratorio de redes → Preparar jugador LAN**.

- **WASD** mueve al jugador; el mouse controla la vista.
- Apunta a un equipo y pulsa **E** para que la cámara lo enfoque y abrir la interacción. Mientras esté abierta, se congelan el movimiento y la cámara.
- Sigue el paso de cableado: haz clic en el conector del primer equipo y luego en el del segundo. Si hace falta cambiar de posición, cierra con Esc; la selección del primer extremo queda guardada.
- Los cables conectan puertos compatibles RJ45, aparecen entre los conectores seleccionados y llevan una cabeza del modelo `NetworkCableHead` en cada extremo.

El gestor recorre primero ocho tramos físicos: cada computador al parchadero de mesa, el extremo de jaula al switch de acceso, los enlaces de switches y routers, y el regreso del segundo switch al segundo computador. Los conectores A–F de mesa y jaula se reconocen por sus etiquetas y los parchaderos siguen siendo pasivos. Esta etapa verifica el cableado, sin configurar protocolos ni ejecutar tráfico IP.

`NetworkCableConnectorSetup` añade conectores movibles a la escena desde el menú **Laboratorio de redes → Crear conectores de puertos**. En la jerarquía, mueve cada objeto `Conector · …` sobre el puerto físico correspondiente; la configuración no cambia la posición de tus equipos.

`Assets/Resources/NetworkCableHead.blend` es una copia del modelo `Assets/Models/cabeza_conector.blend` que permite cargar el cabezal también en tiempo de ejecución. La escena conserva sus posiciones y referencias actuales.
