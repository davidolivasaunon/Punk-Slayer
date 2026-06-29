using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// FICHA DE COMBATIENTE  (dato, ScriptableObject)
// · Define UN personaje del combate: su identidad, su icono de UI y su rig 3D.
// · Es la "capa de datos" que desacopla la LÓGICA (MotorCombate/stats) de la
//   PRESENTACIÓN (AnimadorCombate). Añadir un personaje o un bicho = crear una
//   ficha, sin tocar código.
// · Sirve igual para héroes jugables (el avatar del jugador) y para enemigos
//   (bichos de mazmorra, rivales de arena por su avatar).
//
// Crear: clic derecho en Project ▸ Create ▸ Punk Slayer ▸ Ficha de Combatiente.
// ─────────────────────────────────────────────────────────────────────────────
[CreateAssetMenu(menuName = "Punk Slayer/Ficha de Combatiente", fileName = "Ficha_")]
public class FichaCombatiente : ScriptableObject
{
    [Header("Identidad")]
    [Tooltip("Id ESTABLE y único (no lo cambies una vez en uso): 'javilin', 'robot_colossus'… " +
             "Se guarda en el save y en los snapshots de arena.")]
    public string id;

    [Tooltip("Nombre visible en UI (selector, etc.).")]
    public string nombre;

    [Tooltip("Icono/miniatura para la UI: imagen del jugador en Opciones, selector, ranking…")]
    public Sprite icono;

    [Tooltip("Si está marcado, aparece como opción seleccionable por el jugador (es un héroe). " +
             "Los enemigos/bichos lo dejan desmarcado.")]
    public bool esHeroeJugable = false;

    // ─── Presentación 3D (lo usa el reproductor en la Fase 2/3) ───────────────
    [Header("Rig 3D")]
    [Tooltip("Prefab del modelo riggeado (con su Animator, EventoImpacto, material y capa). " +
             "Se instancia en el escenario del combate. Puede quedar vacío en la Fase 1.")]
    public GameObject prefabRig;

    [Header("Encuadre de cámara")]
    [Tooltip("Orthographic Size sugerido para la cámara que enfoca a este personaje.")]
    public float orthoSize = 1.1f;
    [Tooltip("Rotación Y al colocarlo (Mixamo suele mirar atrás → 180 para mirar a cámara).")]
    public float rotacionY = 180f;
    [Tooltip("Desplazamiento local fino dentro del ancla (para centrar pies/torso).")]
    public Vector3 offsetLocal = Vector3.zero;
    [Tooltip("Ajuste EXTRA de posición SOLO cuando este héroe se usa como rival (lado B, " +
             "p. ej. en la arena), sumado a offsetLocal. Sirve para bajarlo/centrarlo en el " +
             "lado del rival sin mover su colocación como héroe. Ignorado en enemigos.")]
    public Vector3 offsetExtraComoRival = Vector3.zero;

    // Hueco a futuro (sin usar aún): habilidades, stats especiales del personaje, etc.
    // Se añadirán aquí cuando toque, sin romper las fichas existentes.
}
