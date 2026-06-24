using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// EVENTO DE IMPACTO  (sincronización golpe ↔ animación)
// · Va en el MISMO GameObject que el Animator del personaje (el rig).
// · El clip de ATAQUE lleva un Animation Event llamado "Impacto" justo en el
//   frame en que el puño/garra realmente conecta. Al reproducirse ese frame,
//   Unity llama a Impacto() aquí.
// · El AnimadorCombate hace Rearmar() antes de atacar y luego ESPERA a que
//   'Disparado' sea true para resolver el daño y la vuelta. Así cada personaje
//   marca su propio momento de impacto: añadir nuevos personajes "just works".
// ─────────────────────────────────────────────────────────────────────────────
[DisallowMultipleComponent]
public class EventoImpacto : MonoBehaviour
{
    /// <summary>True desde que el clip de ataque alcanza su frame de contacto.</summary>
    public bool Disparado { get; private set; }

    /// <summary>Lo llama el AnimadorCombate antes de cada ataque.</summary>
    public void Rearmar() => Disparado = false;

    /// <summary>Lo llama el Animation Event "Impacto" del clip de ataque.</summary>
    public void Impacto() => Disparado = true;
}
