using UnityEngine;

/// <summary>
/// Controlador global de viento e interacción.
/// No mueve nada directamente, sino que cada frame envía sus valores a TODOS los shaders
/// como variables globales, así todos los materiales reaccionan a la vez
/// sin tener que tocar los materiales uno por uno.
/// No usa render targets (la posición de la esfera es solo un vector global).
/// </summary>
public class WindController : MonoBehaviour
{
    // ---------- VARIABLES VISIBLES EN EL INSPECTOR ----------
    // Al ser "public" aparecen expuestas en el Inspector
    // y se pueden cambiar sin tocar el código.

    [Header("Viento")]
    [Tooltip("Cuánto se dobla la hierba por el viento.")]
    public float windIntensity = 0.3f;

    [Tooltip("Dirección del viento en grados, sobre el plano horizontal (XZ).")]
    [Range(0f, 360f)] public float windDirection = 0f;

    [Tooltip("Velocidad a la que se desplaza el mapa de ruido por el campo.")]
    public float windSpeed = 0.5f;

    [Tooltip("Tiling del mapa de ruido: más alto = rachas más pequeñas y turbulentas.")]
    public float noiseTiling = 0.1f;

    [Header("Interacción")]
    [Tooltip("La esfera que empuja la hierba.")]
    public Transform interactor;

    [Tooltip("Con qué fuerza se empuja la hierba lejos de la esfera.")]
    public float interactionForce = 1f;

    [Tooltip("Distancia (en unidades del mundo) a partir de la cual la esfera ya no afecta.")]
    public float interactionRadius = 2f;

    [Tooltip("Segundos que tarda la hierba en recuperarse cuando la esfera deja de moverse.")]
    public float recoveryTime = 2f;

    // ---------- NOMBRES DE LAS VARIABLES GLOBALES ----------
    // PropertyToID convierte los nombres de las variables en números,
    // porque enviar un número cada frame es más barato que enviar el texto.
    
    static readonly int WindIntensityId = Shader.PropertyToID("_WindIntensity");
    static readonly int WindDirectionId = Shader.PropertyToID("_WindDirection");
    static readonly int WindTimeId = Shader.PropertyToID("_WindTime");
    static readonly int NoiseTilingId = Shader.PropertyToID("_WindNoiseTiling");
    static readonly int InteractorPosId = Shader.PropertyToID("_InteractorPosition");
    static readonly int InteractionForceId = Shader.PropertyToID("_InteractionForce");
    static readonly int InteractionRadiusId = Shader.PropertyToID("_InteractionRadius");
    static readonly int InteractionWeightId = Shader.PropertyToID("_InteractionWeight");

    // ---------- ESTADO INTERNO (no se ve en el Inspector) ----------
    float windTime;               // tiempo acumulado, ya multiplicado por la velocidad
    float interactionWeight;      // 1 = efecto completo, 0 = la hierba ya se ha recuperado
    Vector3 lastInteractorPos;    // posición de la esfera en el frame anterior

    // Update se ejecuta una vez por frame, con el juego en marcha (Play).
    void Update()
    {
        // ----- VIENTO -----

        // El tiempo se acumula AQUÍ en vez de hacer tiempo * velocidad dentro del shader.
        // Si la velocidad se multiplicara en el shader, al cambiarla en el Inspector
        // todo el mapa de ruido saltaría de golpe a otro sitio. Así sigue desde
        // donde estaba y solo cambia el ritmo.
        windTime += Time.deltaTime * windSpeed;

        // Pasamos los grados a un vector (x, z) con seno y coseno.
        // Así el shader solo tiene que multiplicar por la dirección, sin calcular ángulos.
        float angle = windDirection * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));

        // SetGlobal... envía el valor a TODOS los shaders a la vez
        // (variables globales).
        Shader.SetGlobalFloat(WindIntensityId, windIntensity);
        Shader.SetGlobalVector(WindDirectionId, new Vector4(dir.x, dir.y, 0f, 0f));
        Shader.SetGlobalFloat(WindTimeId, windTime);
        Shader.SetGlobalFloat(NoiseTilingId, noiseTiling);

        // ----- INTERACCIÓN CON LA ESFERA -----

        // Solo si hay una esfera asignada en el Inspector (evita errores si está vacía).
        if (interactor != null)
        {
            // ¿Se ha movido la esfera desde el frame anterior?
            // Se compara con un umbral pequeño para no contar como "movimiento"
            // las vibraciones mínimas.
            bool moved = (interactor.position - lastInteractorPos).sqrMagnitude > 0.000001f;
            lastInteractorPos = interactor.position;

            if (moved)
            {
                // Esfera moviéndose: efecto al máximo.
                interactionWeight = 1f;
            }
            else
            {
                // Esfera quieta: el peso baja de 1 a 0 durante 'recoveryTime' segundos.
                // MoveTowards hace que la bajada sea lineal y no dependa de los FPS.
                // Mathf.Max evita dividir entre 0 si recoveryTime se pone a 0.
                interactionWeight = Mathf.MoveTowards(
                    interactionWeight, 0f,
                    Time.deltaTime / Mathf.Max(recoveryTime, 0.001f));
            }

            // Se envía la posición de la esfera al shader, que calculará la distancia
            // de cada vértice de hierba a ella para empujarlo.
            Shader.SetGlobalVector(InteractorPosId, interactor.position);
        }

        // Fuerza, radio y peso (el peso es el que va devolviendo la hierba a su sitio).
        Shader.SetGlobalFloat(InteractionForceId, interactionForce);
        Shader.SetGlobalFloat(InteractionRadiusId, interactionRadius);
        Shader.SetGlobalFloat(InteractionWeightId, interactionWeight);
    }
}