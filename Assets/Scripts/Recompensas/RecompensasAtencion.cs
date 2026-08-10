using System;
using System.Collections.Generic;
using UnityEngine;

// Tipos de recompensa que pueden soltar las "mecánicas de atención" (popup fugaz y
// cadena de cofres). Ampliable en el futuro (equipo, esquirlas, etc.) añadiendo un
// caso aquí y en RecompensasAtencion.Otorgar.
public enum TipoRecompensaAtencion
{
    Oro,
    Chatarra,
    Nucleos,
    HabilidadAleatoria,
    Esquirlas,
    Equipo,
    Llave,
    Buff,
    TicketArena // SIEMPRE añadir al final: las tablas de la escena serializan el índice
}

// UNA entrada de recompensa configurable en el Inspector. La usan las dos mecánicas:
//  - Popup fugaz: lista ponderada (se tira una según 'peso').
//  - Cadena de cofres: una entrada por etapa, escalada con 'multiplicador'.
[Serializable]
public class EntradaRecompensa
{
    public TipoRecompensaAtencion tipo = TipoRecompensaAtencion.Oro;

    [Tooltip("Peso relativo en la tirada aleatoria (solo lo usa el popup fugaz).")]
    public float peso = 1f;

    [Tooltip("Oro: nº de enemigos del piso máximo cuyo oro se otorga.\nChatarra/Núcleos: cantidad base plana.\nLlave/Ticket de Arena: nº de unidades (mínimo 1).")]
    public double cantidadBase = 30;

    [Tooltip("Chatarra/Núcleos: cantidad extra por piso máximo desbloqueado.")]
    public double cantidadPorPiso = 0;

    [Tooltip("Multiplicador global de la cantidad (los cofres lo usan para escalar por etapa).")]
    public double multiplicador = 1;

    [Header("Escalado ligado a fuente (cadena de cofres)")]
    [Tooltip("Si está marcado, ignora cantidadBase/cantidadPorPiso y la cantidad se liga a su fuente natural:\n" +
             "· Chatarra → valor de venta medio del botín de UNA run de la mazmorra de equipo a tu mejor nivel.\n" +
             "· Núcleos → drop de UNA run del Nexo a tu mejor nivel.\n" +
             "· Esquirlas → lo que daría UNA Purga con tu piso máximo (si aún no daría nada, cae a Oro).\n" +
             "El resultado se escala con 'multiplicador' (0.5 = media run/Purga).")]
    public bool ligarAFuente = false;

    [Header("Solo tipo Equipo")]
    [Tooltip("Rareza de la pieza de equipo a soltar (el slot es aleatorio; el nivel = piso máx).")]
    public TierEquipo tierEquipo = TierEquipo.Tier2;

    [Header("Solo tipo Llave")]
    [Tooltip("Id de la mazmorra cuya llave se otorga (\"equipo\", \"nucleos\"...). Vacío = una mazmorra al azar.")]
    public string idMazmorraLlave = "";

    [Header("Solo tipo Buff")]
    public TipoBuff buffTipo = TipoBuff.Oro;
    [Tooltip("Multiplicador del buff (2 = ×2).")]
    public double buffMultiplicador = 2.0;
    [Tooltip("Duración del buff en segundos.")]
    public float buffSegundos = 180f;
}

// Mapeo icono-por-premio compartido por las dos mecánicas (popup fugaz y cofres).
// Los sprites los asigna el menú "Punk Slayer/Recompensas/Cablear iconos de loot"
// (lee los PNG de Assets/UI/Loot) o a mano en el Inspector.
[Serializable]
public class IconosRecompensaAtencion
{
    public Sprite oro;
    public Sprite chatarra;
    public Sprite nucleos;
    public Sprite esquirlas;
    public Sprite habilidad;
    public Sprite equipo;
    public Sprite buffOro;
    public Sprite buffDano;
    public Sprite llaveEquipo;
    public Sprite llaveNucleos;
    public Sprite ticketArena;

    // Sprite del premio de una entrada (null si no hay arte para ese premio).
    // Llave sin mazmorra fija ("" = al azar) enseña la de equipo como genérica.
    public Sprite SpriteDe(EntradaRecompensa e)
    {
        return e != null ? SpriteDe(e, e.tipo) : null;
    }

    // Variante con el tipo REALMENTE entregado: los fallbacks de Otorgar pueden
    // convertir la entrada en Oro (habilidad sin desbloquear, Purga a cero...) y el
    // icono debe enseñar lo que se da, no lo que la tabla pedía. Buff/Llave siguen
    // leyendo su subtipo de la entrada.
    public Sprite SpriteDe(EntradaRecompensa e, TipoRecompensaAtencion tipoReal)
    {
        if (e == null) return null;
        switch (tipoReal)
        {
            case TipoRecompensaAtencion.Oro:                return oro;
            case TipoRecompensaAtencion.Chatarra:           return chatarra;
            case TipoRecompensaAtencion.Nucleos:            return nucleos;
            case TipoRecompensaAtencion.Esquirlas:          return esquirlas;
            case TipoRecompensaAtencion.HabilidadAleatoria: return habilidad;
            case TipoRecompensaAtencion.Equipo:             return equipo;
            case TipoRecompensaAtencion.Buff:
                return e.buffTipo == TipoBuff.Dano ? buffDano : buffOro;
            case TipoRecompensaAtencion.Llave:
                return e.idMazmorraLlave == ControladorMazmorra.ID_NUCLEOS ? llaveNucleos : llaveEquipo;
            case TipoRecompensaAtencion.TicketArena:    return ticketArena;
        }
        return null;
    }
}

// Resolutor sin estado: otorga una recompensa y tira de la tabla ponderada.
public static class RecompensasAtencion
{
    // Otorga la recompensa 'e' y devuelve una etiqueta legible para el feedback (o "").
    // 'skills' puede ser null (entonces HabilidadAleatoria cae a Oro).
    public static string Otorgar(EntradaRecompensa e, GameManager gm, ActiveSkillManager skills)
    {
        TipoRecompensaAtencion ignorado;
        return Otorgar(e, gm, skills, out ignorado);
    }

    // Variante que informa del tipo REALMENTE entregado (los fallbacks internos pueden
    // acabar dando Oro): el llamante debe elegir el icono del feedback con ese tipo,
    // no con e.tipo, para no enseñar mecánicas aún bloqueadas.
    public static string Otorgar(EntradaRecompensa e, GameManager gm, ActiveSkillManager skills,
                                 out TipoRecompensaAtencion tipoOtorgado)
    {
        tipoOtorgado = e != null ? e.tipo : TipoRecompensaAtencion.Oro;
        if (e == null || gm == null) return "";

        TipoRecompensaAtencion tipo = e.tipo;
        double mult = e.multiplicador <= 0 ? 1 : e.multiplicador;

        // HabilidadAleatoria: activa una habilidad gratis; si no puede, cae a Oro.
        if (tipo == TipoRecompensaAtencion.HabilidadAleatoria)
        {
            string nombre = skills != null ? skills.ActivarHabilidadAleatoriaGratis() : null;
            if (!string.IsNullOrEmpty(nombre))
                return "¡" + nombre + "!";
            tipo = TipoRecompensaAtencion.Oro; // fallback
        }

        // Esquirlas ligadas a fuente: si el RÉCORD de piso (no el de la run actual,
        // que la Purga resetea) sigue por debajo del mínimo, cae a Oro para que el
        // cofre no salga vacío.
        if (tipo == TipoRecompensaAtencion.Esquirlas && e.ligarAFuente &&
            gm.CalcularEsquirlasGanadasPorPisoMaximoHistorico() < 1)
            tipo = TipoRecompensaAtencion.Oro;

        tipoOtorgado = tipo;
        int pisoMax = Mathf.Max(1, gm.nivelMaximoDesbloqueado);

        switch (tipo)
        {
            case TipoRecompensaAtencion.Oro:
            {
                double oroEnemigo = gm.OroDeUnEnemigoPisoActual();
                double cantidad = oroEnemigo * Math.Max(0, e.cantidadBase) * mult;
                if (cantidad < 1) cantidad = 1;
                gm.AnadirOro(cantidad);
                return "+" + gm.FormatearNumero(cantidad) + " " + IconosMoneda.Oro;
            }
            case TipoRecompensaAtencion.Chatarra:
            {
                double bruta = e.ligarAFuente
                    ? ChatarraDeUnaRunEquipo()
                    : e.cantidadBase + e.cantidadPorPiso * pisoMax;
                long cantidad = ClampLong(bruta * mult);
                gm.AnadirChatarra(cantidad);
                return "+" + gm.FormatearNumero(cantidad) + " " + IconosMoneda.Chatarra;
            }
            case TipoRecompensaAtencion.Nucleos:
            {
                double bruta = e.cantidadBase + e.cantidadPorPiso * pisoMax;
                if (e.ligarAFuente && ControladorMazmorra.Instance != null)
                    bruta = ControladorMazmorra.Instance.PreviewNucleos(
                        ControladorMazmorra.ID_NUCLEOS, NivelMazmorra(ControladorMazmorra.ID_NUCLEOS));
                long cantidad = ClampLong(bruta * mult);
                gm.AnadirNucleos(cantidad);
                return "+" + gm.FormatearNumero(cantidad) + " " + IconosMoneda.Nucleos;
            }
            case TipoRecompensaAtencion.Esquirlas:
            {
                // Piso RÉCORD (no el de la run actual): así este premio no se
                // desploma justo después de una Purga, cuando nivelMaximoDesbloqueado
                // vuelve a 1 pero el jugador ya ha llegado mucho más lejos alguna vez.
                double bruta = e.ligarAFuente
                    ? gm.CalcularEsquirlasGanadasPorPisoMaximoHistorico()
                    : e.cantidadBase + e.cantidadPorPiso * gm.ObtenerPisoMaximoHistorico();
                long cantidad = ClampLong(bruta * mult);
                gm.AnadirEsquirlasSagradas(cantidad);
                return "+" + gm.FormatearNumero(cantidad) + " " + IconosMoneda.Esquirlas;
            }
            case TipoRecompensaAtencion.Llave:
            {
                long cantidad = ClampLong(Math.Max(1, e.cantidadBase) * mult);
                string idMazmorra = ResolverIdLlave(e);
                gm.AnadirLlaves(idMazmorra, cantidad);
                string prefijo = cantidad == 1 ? "+1 " : "+" + gm.FormatearNumero(cantidad) + " ";
                return prefijo + NombreLlave(idMazmorra);
            }
            case TipoRecompensaAtencion.TicketArena:
            {
                long cantidad = ClampLong(Math.Max(1, e.cantidadBase) * mult);
                gm.AnadirTicketsArena(cantidad);
                return cantidad == 1
                    ? "+1 Ticket de Arena"
                    : "+" + gm.FormatearNumero(cantidad) + " Tickets de Arena";
            }
            case TipoRecompensaAtencion.Equipo:
                return OtorgarEquipo(e, gm, ref tipoOtorgado);
            case TipoRecompensaAtencion.Buff:
            {
                if (GestorBuffs.Instance != null)
                    GestorBuffs.Instance.ActivarBuff(e.buffTipo, e.buffMultiplicador, e.buffSegundos);
                return EtiquetaBuff(e);
            }
        }
        return "";
    }

    // Tipo que 'e' ENTREGARÍA ahora mismo, aplicando los mismos fallbacks a Oro que
    // Otorgar pero SIN efectos secundarios. Para iconos que se enseñan por adelantado
    // (cadena de cofres); al reclamar, el out de Otorgar es la verdad exacta.
    public static TipoRecompensaAtencion TipoPrevisto(EntradaRecompensa e, GameManager gm,
                                                      ActiveSkillManager skills)
    {
        if (e == null) return TipoRecompensaAtencion.Oro;

        if (e.tipo == TipoRecompensaAtencion.HabilidadAleatoria &&
            (skills == null || !skills.HayHabilidadGratisCandidata()))
            return TipoRecompensaAtencion.Oro;

        if (e.tipo == TipoRecompensaAtencion.Esquirlas && e.ligarAFuente &&
            gm != null && gm.CalcularEsquirlasGanadasPorPisoMaximoHistorico() < 1)
            return TipoRecompensaAtencion.Oro;

        if (e.tipo == TipoRecompensaAtencion.Equipo && GestorEquipoDios.Instance == null)
            return TipoRecompensaAtencion.Oro;

        return e.tipo;
    }

    // Genera una pieza de equipo del tier indicado (slot aleatorio, nivel = piso máx),
    // la mete al inventario y enciende el aviso de botín nuevo. Si no se puede, cae a Oro.
    private static string OtorgarEquipo(EntradaRecompensa e, GameManager gm,
                                        ref TipoRecompensaAtencion tipoOtorgado)
    {
        if (GestorEquipoDios.Instance == null)
        {
            tipoOtorgado = TipoRecompensaAtencion.Oro;
            double oro = gm.OroDeUnEnemigoPisoActual() * 30;
            gm.AnadirOro(oro < 1 ? 1 : oro);
            return "+" + gm.FormatearNumero(oro) + " " + IconosMoneda.Oro;
        }

        SlotEquipo[] slots = (SlotEquipo[])Enum.GetValues(typeof(SlotEquipo));
        SlotEquipo slot = slots[UnityEngine.Random.Range(0, slots.Length)];
        int nivel = Mathf.Max(1, gm.nivelMaximoDesbloqueado);

        ItemEquipo item = GeneradorEquipo.GenerarItem(slot, e.tierEquipo, nivel);
        GestorEquipoDios.Instance.AnadirAlInventario(item);
        GestorEquipoDios.Instance.NotificarDrop(item);
        return "¡Equipo nuevo!";
    }

    // Mejor nivel superado (mínimo 1) de una mazmorra, para valorar recompensas
    // ligadas a fuente. Si no hay controlador/estado, vale 1 (nivel de entrada).
    private static int NivelMazmorra(string id)
    {
        EstadoMazmorra estado = ControladorMazmorra.Instance != null
            ? ControladorMazmorra.Instance.ObtenerEstado(id)
            : null;
        return Math.Max(1, estado != null ? estado.nivelSuperado : 1);
    }

    // Valor de venta ESPERADO (en chatarra) del botín de UNA run de la mazmorra de
    // equipo a tu mejor nivel: piezas medias × precio medio por pieza según la tabla
    // de drops real (con boost de superjefe). Así la recompensa del cofre queda
    // balanceada por construcción con lo que da esa mazmorra.
    private static double ChatarraDeUnaRunEquipo()
    {
        int nivel = NivelMazmorra(ControladorMazmorra.ID_EQUIPO);
        int piso = GeneradorJefeMazmorra.PisoEquivalente(nivel);

        double precioMedio = 0;
        foreach (var kv in TablaDropsEquipo.ProbabilidadesPorTier(piso, esSuperjefe: true))
            precioMedio += kv.Value / 100.0 * TablaDropsEquipo.PrecioVentaTier(kv.Key);

        double piezasMedias = (ControladorMazmorra.PIEZAS_MIN + ControladorMazmorra.PIEZAS_MAX) / 2.0;
        return piezasMedias * precioMedio;
    }

    // Mazmorra cuya llave se entrega: la configurada en la entrada o, si va vacía,
    // una al azar entre las mazmorras que conoce el controlador.
    private static string ResolverIdLlave(EntradaRecompensa e)
    {
        if (e != null && !string.IsNullOrEmpty(e.idMazmorraLlave)) return e.idMazmorraLlave;

        List<string> ids = ControladorMazmorra.Instance != null
            ? ControladorMazmorra.Instance.IdsMazmorras()
            : new List<string> { ControladorMazmorra.ID_EQUIPO, ControladorMazmorra.ID_NUCLEOS };
        return ids[UnityEngine.Random.Range(0, ids.Count)];
    }

    // Nombre corto de la llave para el feedback ("+1 Llave de Botín").
    private static string NombreLlave(string id)
    {
        switch (id)
        {
            case ControladorMazmorra.ID_EQUIPO: return "Llave de Botín";
            case ControladorMazmorra.ID_NUCLEOS: return "Llave de Núcleos";
            default: return "Llave (" + id + ")";
        }
    }

    private static string EtiquetaBuff(EntradaRecompensa e)
    {
        string que = e.buffTipo == TipoBuff.Oro ? "Oro" : "Daño";
        int min = Mathf.RoundToInt(e.buffSegundos / 60f);
        string dur = min >= 1 ? min + " min" : Mathf.RoundToInt(e.buffSegundos) + "s";
        return "×" + e.buffMultiplicador.ToString("0.#") + " " + que + " " + dur;
    }

    // Elige una entrada según su peso. Ignora entradas nulas o de peso <= 0.
    public static EntradaRecompensa TirarPonderada(List<EntradaRecompensa> tabla)
    {
        if (tabla == null || tabla.Count == 0) return null;

        float total = 0f;
        for (int i = 0; i < tabla.Count; i++)
            if (tabla[i] != null && tabla[i].peso > 0f) total += tabla[i].peso;

        if (total <= 0f) return tabla[0];

        float r = UnityEngine.Random.value * total;
        for (int i = 0; i < tabla.Count; i++)
        {
            if (tabla[i] == null || tabla[i].peso <= 0f) continue;
            r -= tabla[i].peso;
            if (r <= 0f) return tabla[i];
        }
        return tabla[tabla.Count - 1];
    }

    private static long ClampLong(double valor)
    {
        if (valor < 1) return 1;
        if (valor >= long.MaxValue) return long.MaxValue;
        return (long)valor;
    }
}
