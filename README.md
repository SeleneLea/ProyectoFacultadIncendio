# Simulacro de incendio FICCT — Segundo Parcial

Videojuego en primera persona (Unity 6000.4.9f1, URP): suena la alarma en el módulo 236 y hay que rescatar
a las personas heridas y llegar al punto de encuentro.

## Cómo jugar

- **Desde el editor:** abrir `Assets/_Proyecto/00_Raiz/Escenas/Raiz.unity` y presionar Play.
- **Ejecutable:** `Build/SimulacroFICCT.exe` (no necesita Unity).

| Control | Acción |
|---|---|
| WASD / flechas | Moverse |
| Mouse | Mirar |
| Shift | Correr |
| C / Ctrl | Agacharse (menos daño por humo) |
| Espacio | Saltar (junto a la baranda del balcón, salta a planta baja) |
| E | Interactuar (alarma, herido, extintor, puerta, ascensor) |
| Clic izquierdo | Cerrar / abrir la puerta apuntada; mantener para usar el extintor |
| F | Terminar el simulacro en el punto de encuentro aunque falten heridos |
| R | Reiniciar (en la pantalla de resultados) |
| Esc | Soltar el mouse; una segunda vez cierra el juego |

## Misiones

1. Activar un pulsador de alarma (si nadie lo hace, suena sola a los 90 s).
2. Rescatar a las 3 personas heridas (pisos 1, 2 y 4), que se desmayan al empezar el incendio: apuntarlas, **E**, y
   guiarlas hasta afuera.
3. Llegar al punto de encuentro (patio, junto al parqueo).
4. Llamar a los bomberos con **E** desde la computadora del fondo de la biblioteca (planta baja). Si se hace antes del minuto 5:30,
   el incendio no consume el edificio (`06_Misiones/Scripts/LlamadaBomberos.cs`).

Además hay 2 personas desorientadas que no se mueven hasta que el jugador las guía. El panel de misiones indica en qué
pisos necesitan ayuda y, si es tu piso, se ven con un borde brillante a través de las paredes.

Hay aulas incendiadas: **cerrar su puerta** impide que el humo pase al pasillo.

El daño por humo se recupera al respirar aire limpio. Las quemaduras y los golpes no: quedan marcados en marrón en la
barra de vida. A los 3 minutos de la alarma el fuego deja el ascensor fuera de servicio.

**Éxito:** llegar al punto de encuentro con los 3 heridos fuera. **Fracaso:** quedarse sin vida,
pasar 5 minutos y medio desde la alarma, o terminar (F) sin todos los heridos. Llamar a los bomberos no es
obligatorio para ganar: si no se llaman, la pantalla final avisa que el edificio se consumió.

A los 2 minutos se produce el derrumbe. A los 4 el incendio se descontrola y a los 5:30 todo el edificio está en llamas
(`04_Incendio/Fuego/Scripts/IncendioTotal.cs`). La pantalla final cuenta como víctimas a quienes quedaron dentro.

## Salidas

- Puerta principal (frente del hall).
- Salida de emergencia por el hall/galería (queda bloqueada por un derrumbe a los 2 minutos).
- Balcón del piso 1: se puede saltar a planta baja perdiendo vida.
- Las escaleras conectan todos los pisos. El ascensor funciona, pero un letrero advierte no usarlo en incendio.

## Dónde está cada requerimiento

Todas las rutas son relativas a `Assets/_Proyecto/`. En el código, buscar la etiqueta `[REQ` para saltar a cada punto.

### 1. Ambiente FICCT

| Punto | Ubicación |
|---|---|
| Edificio, patio, límites y colisionadores | escena `02_Edificio/Escenas/Edificio.unity` |
| Salto desde el balcón | `05_Personajes/Jugador/Scripts/SaltoBalcon.cs` |

### 2. Personas con NavMesh

| Punto | Ubicación |
|---|---|
| Construcción de la NavMesh | `05_Personajes/Personas/Scripts/MallaNavegacion.cs` → `Construir()` |
| 20+ personas repartidas por piso | `05_Personajes/Personas/Scripts/GestorPersonas.cs` → `Crear()`, campo `personasPorPiso` |
| Actividad antes de la alarma | `05_Personajes/Personas/Scripts/Persona.cs` → `Update()` (rondas) |
| Evacuación al punto de encuentro | `Persona.cs` → `Alarmar()`, `Evacuar()`, `IrAlPunto()` |
| Velocidades y rutas distintas | `GestorPersonas.cs` → `CrearPersona()`; `Persona.cs` → `porLaPrincipal` |
| Persona desorientada | `GestorPersonas.cs` → campo `desorientadas`; `Persona.cs` → `Interactuar()` |

### 3. Misiones y resultados

| Punto | Ubicación |
|---|---|
| Personas atrapadas / heridas | `GestorPersonas.cs` → campo `heridas` |
| Desmayo sin atravesar muebles | `Persona.cs` → `Desmayarse()`; `GestorPersonas.cs` → `LugarParaCaer()` |
| Apuntar para rescatar | `05_Personajes/Jugador/Scripts/ControladorJugador.cs` → `PersonaApuntada()` |
| Funcionarios encerrados (Decano 50, directores 20, administrativos 10) | `GestorPersonas.cs` → campo `funcionarios` |
| Puertas de las oficinas cerradas al iniciar | `02_Edificio/Scripts/Puerta.cs` → `DeOficinas()` |
| Puntos por salvarlos | `GestorMisiones.cs` → `Contar()` |
| Seguir al jugador con E | `Persona.cs` → `Interactuar()`; interfaz `01_Compartido/Scripts/IInteractuable.cs` |
| Misión extra: pulsador de alarma | `03_Emergencia/Alarma/Scripts/SistemaAlarma.cs` |
| Cronómetro, éxito y fracaso | `06_Misiones/Scripts/GestorMisiones.cs` |
| Pantalla de resultados y reinicio | `07_Interfaz/Resultados/Scripts/PantallaResultados.cs`; `00_Raiz/Scripts/CargadorEscenas.cs` → `Reiniciar()` |

### 4. Requerimientos nuevos

| Punto | Ubicación |
|---|---|
| 4.1 Extintor (raycast + partículas) | `04_Incendio/Extintor/Scripts/Extintor.cs` → `Update()`; posiciones en `GestorExtintores.cs` |
| 4.1 Fuegos pequeños y grandes | `04_Incendio/Fuego/Scripts/Fuego.cs` → `Rociar()`, constante `TamGrande` |
| 4.2 Propagación con corrutina | `04_Incendio/Fuego/Scripts/PropagacionFuego.cs` → `Propagar()`, arreglo `focos` |
| 4.2 Daño por humo de pie / agachado | `04_Incendio/Humo/Scripts/GestorHumo.cs` → `danoDePie`, `danoAgachado` |
| 4.2 Puertas que contienen el humo | `02_Edificio/Scripts/Puerta.cs`; `GestorHumo.cs` → `LlenarAula()`, `Update()` |
| 4.1 Aviso de fuego grande al rociar 2,5 s | `Extintor.cs` → `segundosParaRendirse` |
| Colisión jugador–personas | `Persona.cs` → `ApartarseDelJugador()` |
| Letreros de número de piso | `03_Emergencia/Senalizacion/Scripts/Senalizacion.cs` → `LetrerosDePiso()` |
| 4.3 Ruta bloqueada (NavMeshObstacle con carve) | `04_Incendio/RutaBloqueada/Scripts/RutaBloqueada.cs` |
| 4.2 Recuperar vida en aire limpio | `05_Personajes/Jugador/Scripts/SaludJugador.cs` → `Update()` |
| Extra: avería del ascensor por el fuego | `04_Incendio/Fuego/Scripts/AveriaAscensor.cs`; `02_Edificio/Scripts/Ascensor.cs` |
| Extra: resaltado de personas por rescatar | `05_Personajes/Personas/Materiales/Resalte.shader`; `GestorPersonas.cs` → `Resaltar()` |
| 4.4 Material Shader Graph | `03_Emergencia/Senalizacion/Shaders/SenalSalida.shadergraph` y `Materiales/SenalSalida.mat` |
| 4.4 Estados normal / emergencia / bloqueada | `03_Emergencia/Senalizacion/Scripts/Senalizacion.cs` → `Pintar()`, `Estado()` |
| 4.4 Corte de luces y luces de emergencia | `03_Emergencia/Iluminacion/Scripts/IluminacionEmergencia.cs` → `Cortar()` |

## Cómo modificar

- Cantidades, posiciones y tiempos están como campos al inicio de cada script y se ven en el Inspector
  del objeto correspondiente en la escena del módulo. **El valor del Inspector manda sobre el del código.**
- El menú **Proyecto → Simulacro → Montar escenas** vuelve a crear las escenas de los módulos con los valores
  del código (se pierden los cambios hechos en el Inspector). No toca la escena Edificio.
