#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Arma TODO el juego de la Evaluación 4 automáticamente: materiales, prefabs, Escenario 1,
/// compuerta, Escenario 2, obstáculos, checkpoints, monedas, bonus, jugador, cámara, HUD (TextMeshPro)
/// y pantallas de Victoria/Derrota. Se ejecuta solo la primera vez que se abre el proyecto.
/// Para reconstruir: menú  Farol Eval4 > 1. Construir el juego
/// </summary>
[InitializeOnLoad]
public static class FarolBuilder4
{
    private const string RutaEscena = "Assets/Scenes/Nivel_FarolDeBruma_Eval4.unity";
    private const string DirMateriales = "Assets/Materiales";
    private const string DirPrefabs = "Assets/Prefabs";
    private const string DirEscenas = "Assets/Scenes";
    private const string ClaveSesion = "FarolBuilder4_intentoAuto";
    private const string ClavePendienteTMP = "FarolBuilder4_esperaTMP";
    private const string ClaveLimiteTMP = "FarolBuilder4_limiteTMP";

    private static readonly Color ColorNiebla = new Color(0.10f, 0.14f, 0.22f);

    private static Shader shader;
    private static Material mPasto, mPiedra, mMadera, mNox, mOro, mCristal, mFaroBlanco, mFaroRojo,
                            mLuzFaro, mMar, mPeligro, mCompuerta, mCheckOff, mCheckOn,
                            mSueloRuina, mRuina, mPasarela;
    private static GameObject pMoneda, pBonus, pPatrulla, pAspa, pCheckpoint;

    // ------------------------------------------------------------ ARRANQUE AUTOMÁTICO

    static FarolBuilder4()
    {
        EditorApplication.update += Vigilante;
    }

    private static void Vigilante()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;

        // Etapa 2: estábamos esperando que termine de importarse TextMeshPro
        if (SessionState.GetBool(ClavePendienteTMP, false))
        {
            if (TMPListo())
            {
                SessionState.SetBool(ClavePendienteTMP, false);
                EditorApplication.update -= Vigilante;
                Construir();
            }
            else if (EditorApplication.timeSinceStartup > SessionState.GetFloat(ClaveLimiteTMP, 0f))
            {
                SessionState.SetBool(ClavePendienteTMP, false);
                EditorApplication.update -= Vigilante;
                AvisoTMPManual();
            }
            return;
        }

        EditorApplication.update -= Vigilante;
        if (SessionState.GetBool(ClaveSesion, false)) return;   // un solo intento automático por sesión
        SessionState.SetBool(ClaveSesion, true);

        if (File.Exists(RutaEscena)) return;                    // ya estaba construido
        Construir();
    }

    [MenuItem("Farol Eval4/1. Construir el juego")]
    public static void ConstruirDesdeMenu()
    {
        Construir();
    }

    [MenuItem("Farol Eval4/2. Abrir la escena del juego")]
    public static void AbrirEscena()
    {
        if (File.Exists(RutaEscena) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(RutaEscena);
    }

    // ------------------------------------------------------------ TEXTMESHPRO

    private static bool TMPListo()
    {
        if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) return false;
        return TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null;
    }

    private static bool ImportarTMP()
    {
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        if (info == null) return false;

        string ruta = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
        if (!File.Exists(ruta)) return false;

        AssetDatabase.ImportPackage(ruta, false);   // false = sin ventana, importa directo
        return true;
    }

    private static void AvisoTMPManual()
    {
        EditorUtility.DisplayDialog("Faro de Bruma - TextMeshPro",
            "Falta importar TextMeshPro.\n\n1) Menú Window > TextMeshPro > Import TMP Essential Resources\n" +
            "2) Presiona Import\n3) Menú Farol Eval4 > 1. Construir el juego", "Entendido");
    }

    // ------------------------------------------------------------ CONSTRUCCIÓN

    public static void Construir()
    {
        if (!TMPListo())
        {
            if (!ImportarTMP())
            {
                AvisoTMPManual();
                return;
            }
            SessionState.SetBool(ClavePendienteTMP, true);
            SessionState.SetFloat(ClaveLimiteTMP, (float)(EditorApplication.timeSinceStartup + 240.0));
            EditorApplication.update -= Vigilante;
            EditorApplication.update += Vigilante;
            Debug.Log("[FarolBuilder4] Importando TextMeshPro... el juego se construirá apenas termine.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory(DirMateriales);
        Directory.CreateDirectory(DirPrefabs);
        Directory.CreateDirectory(DirEscenas);
        AssetDatabase.Refresh();

        AsegurarTag("Coleccionable");
        AsegurarTag("BonusTiempo");
        AsegurarTag("Peligro");
        AsegurarTag("Checkpoint");

        shader = ElegirShader();
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Faro de Bruma", "No se encontró un shader válido.", "Cerrar");
            return;
        }

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CrearMateriales();
        CrearPrefabs();
        ConfigurarAmbiente();

        Transform raiz = Vacio("Escenario", null);
        ConstruirEscenario1(raiz);
        ConstruirEscenario2(raiz);
        ConstruirObstaculos();
        ColocarCheckpoints();
        ColocarColeccionables();

        GameObject jugador = CrearJugador();
        CrearCamara(jugador.transform);
        CrearLuzDireccional();
        CrearMusica();
        CrearInterfazYManager(jugador);

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
        PlayerSettings.productName = "El Faro de Bruma 3D - Eval 4";
        Selection.activeGameObject = jugador;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("El Faro de Bruma 3D - Evaluación 4",
            "Juego construido.\n\nEscena: " + RutaEscena + "\n\nPresiona Play para jugar.", "Entendido");
    }

    // ------------------------------------------------------------ MATERIALES

    private static Shader ElegirShader()
    {
        bool urp = GraphicsSettings.currentRenderPipeline != null ||
                   GraphicsSettings.defaultRenderPipeline != null;

        Shader s = urp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (s == null) s = Shader.Find("Standard");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
        return s;
    }

    private static Material CrearMaterial(string nombre, Color color, float metalico, float brillo, float emision)
    {
        Material m = new Material(shader);
        m.name = nombre;

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metalico);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillo);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillo);

        if (emision > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(color.r * emision, color.g * emision, color.b * emision, 1f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        string ruta = DirMateriales + "/" + nombre + ".mat";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    private static void CrearMateriales()
    {
        // Escenario 1 (verde y piedra gris)
        mPasto      = CrearMaterial("Pasto",       new Color(0.28f, 0.55f, 0.30f), 0f,   0.15f, 0f);
        mPiedra     = CrearMaterial("Piedra",      new Color(0.45f, 0.47f, 0.52f), 0f,   0.20f, 0f);
        mMadera     = CrearMaterial("Madera",      new Color(0.55f, 0.36f, 0.20f), 0f,   0.10f, 0f);
        // Escenario 2 (ruinas moradas)
        mSueloRuina = CrearMaterial("SueloRuina",  new Color(0.25f, 0.20f, 0.33f), 0f,   0.30f, 0f);
        mRuina      = CrearMaterial("Ruina",       new Color(0.52f, 0.44f, 0.65f), 0f,   0.25f, 0f);
        mPasarela   = CrearMaterial("Pasarela",    new Color(0.30f, 0.20f, 0.14f), 0f,   0.10f, 0f);
        // Personaje, ítems y decoración
        mNox        = CrearMaterial("Nox",         new Color(0.70f, 0.95f, 1.00f), 0f,   0.60f, 0.5f);
        mOro        = CrearMaterial("Oro",         new Color(1.00f, 0.78f, 0.10f), 0.5f, 0.50f, 0f);
        mCristal    = CrearMaterial("Cristal",     new Color(0.20f, 0.90f, 1.00f), 0f,   0.90f, 1.5f);
        mFaroBlanco = CrearMaterial("FaroBlanco",  new Color(0.92f, 0.92f, 0.90f), 0f,   0.25f, 0f);
        mFaroRojo   = CrearMaterial("FaroRojo",    new Color(0.80f, 0.15f, 0.12f), 0f,   0.25f, 0f);
        mLuzFaro    = CrearMaterial("LuzFaro",     new Color(1.00f, 0.90f, 0.40f), 0f,   0.50f, 2.0f);
        mMar        = CrearMaterial("Mar",         new Color(0.08f, 0.22f, 0.40f), 0.1f, 0.80f, 0f);
        // Interacción
        mPeligro    = CrearMaterial("Peligro",     new Color(1.00f, 0.25f, 0.10f), 0f,   0.30f, 1.2f);
        mCompuerta  = CrearMaterial("Compuerta",   new Color(0.80f, 0.10f, 0.10f), 0f,   0.30f, 0.6f);
        mCheckOff   = CrearMaterial("CheckpointOff", new Color(0.55f, 0.55f, 0.60f), 0f, 0.20f, 0f);
        mCheckOn    = CrearMaterial("CheckpointOn",  new Color(0.20f, 1.00f, 0.40f), 0f, 0.30f, 1.0f);
    }

    // ------------------------------------------------------------ PREFABS

    private static void CrearPrefabs()
    {
        // MONEDA: disco dorado que gira sobre su eje vertical
        GameObject moneda = new GameObject("Moneda");
        moneda.tag = "Coleccionable";
        SphereCollider scM = moneda.AddComponent<SphereCollider>();
        scM.isTrigger = true;
        scM.radius = 0.8f;
        Rigidbody rbM = moneda.AddComponent<Rigidbody>();
        rbM.useGravity = false;
        rbM.isKinematic = true;
        moneda.AddComponent<Moneda>();
        moneda.AddComponent<Rotador>().velocidadGiro = new Vector3(0f, 150f, 0f);
        Pieza("Disco", PrimitiveType.Cylinder, moneda.transform, Vector3.zero, new Vector3(0.8f, 0.06f, 0.8f), mOro, false, new Vector3(90f, 0f, 0f));
        pMoneda = GuardarPrefab(moneda, "Moneda");

        // BONUS DE TIEMPO: cristal compuesto por 3 piezas
        GameObject bonus = new GameObject("BonusTiempo");
        bonus.tag = "BonusTiempo";
        SphereCollider scB = bonus.AddComponent<SphereCollider>();
        scB.isTrigger = true;
        scB.radius = 0.9f;
        Rigidbody rbB = bonus.AddComponent<Rigidbody>();
        rbB.useGravity = false;
        rbB.isKinematic = true;
        bonus.AddComponent<Rotador>().velocidadGiro = new Vector3(0f, 220f, 40f);
        Pieza("Cristal", PrimitiveType.Sphere, bonus.transform, Vector3.zero, Vector3.one * 0.8f, mCristal, false);
        Pieza("Anillo", PrimitiveType.Cylinder, bonus.transform, Vector3.zero, new Vector3(1.4f, 0.03f, 1.4f), mOro, false, new Vector3(65f, 0f, 0f));
        Pieza("Punta", PrimitiveType.Cube, bonus.transform, new Vector3(0f, 0.65f, 0f), Vector3.one * 0.3f, mOro, false, new Vector3(45f, 45f, 0f));
        pBonus = GuardarPrefab(bonus, "BonusTiempo");

        // OBSTÁCULO PATRULLA: cubo peligroso que va y viene
        GameObject patrulla = GameObject.CreatePrimitive(PrimitiveType.Cube);
        patrulla.name = "ObstaculoPatrulla";
        patrulla.tag = "Peligro";
        patrulla.transform.localScale = Vector3.one * 1.2f;
        patrulla.GetComponent<MeshRenderer>().sharedMaterial = mPeligro;
        Rigidbody rbP = patrulla.AddComponent<Rigidbody>();
        rbP.useGravity = false;
        rbP.isKinematic = true;
        patrulla.AddComponent<ObstaculoPatrulla>();
        pPatrulla = GuardarPrefab(patrulla, "ObstaculoPatrulla");

        // OBSTÁCULO GIRATORIO: aspa que gira sin parar
        GameObject aspa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        aspa.name = "ObstaculoGiratorio";
        aspa.tag = "Peligro";
        aspa.transform.localScale = new Vector3(9f, 0.5f, 0.6f);
        aspa.GetComponent<MeshRenderer>().sharedMaterial = mPeligro;
        Rigidbody rbA = aspa.AddComponent<Rigidbody>();
        rbA.useGravity = false;
        rbA.isKinematic = true;
        aspa.AddComponent<ObstaculoGiratorio>();
        pAspa = GuardarPrefab(aspa, "ObstaculoGiratorio");

        // CHECKPOINT: mástil + bandera (cambia a verde al activarse)
        GameObject cp = new GameObject("Checkpoint");
        cp.tag = "Checkpoint";
        BoxCollider bc = cp.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, 1.5f, 0f);
        bc.size = new Vector3(4f, 3f, 2f);
        Pieza("Mastil", PrimitiveType.Cylinder, cp.transform, new Vector3(-1.4f, 1.2f, 0f), new Vector3(0.12f, 1.2f, 0.12f), mPiedra, false);
        GameObject bandera = Pieza("Bandera", PrimitiveType.Cube, cp.transform, new Vector3(-0.95f, 2.0f, 0f), new Vector3(0.9f, 0.55f, 0.05f), mCheckOff, false);
        Checkpoint scriptCp = cp.AddComponent<Checkpoint>();
        scriptCp.bandera = bandera.GetComponent<MeshRenderer>();
        scriptCp.materialActivo = mCheckOn;
        pCheckpoint = GuardarPrefab(cp, "Checkpoint");
    }

    private static GameObject GuardarPrefab(GameObject go, string nombre)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, DirPrefabs + "/" + nombre + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ------------------------------------------------------------ AMBIENTE

    private static void ConfigurarAmbiente()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.30f, 0.34f, 0.42f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = ColorNiebla;
        RenderSettings.fogDensity = 0.010f;
    }

    // ------------------------------------------------------------ ESCENARIO 1: ACANTILADO

    private static void ConstruirEscenario1(Transform raiz)
    {
        Transform e1 = Vacio("Escenario1_Acantilado", raiz);
        Transform suelo = Vacio("Suelo", e1);
        Transform paredes = Vacio("Paredes", e1);
        Transform barreras = Vacio("Barreras", e1);

        // Plataformas: baja (Y=0) y alta (Y=4)
        Pieza("Plataforma_Baja", PrimitiveType.Cube, suelo, new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), mPasto);
        Pieza("Plataforma_Alta", PrimitiveType.Cube, suelo, new Vector3(0f, 3.5f, 32f), new Vector3(20f, 1f, 20f), mPasto);

        // Rampa inclinada: sube 4 m a lo largo de 12 m (de Z=10 a Z=22)
        float z0 = 10f, z1 = 22f, alto = 4f, ancho = 8f, grosor = 1f;
        float largoH = z1 - z0;
        float angulo = Mathf.Atan2(alto, largoH) * Mathf.Rad2Deg;
        float largo = Mathf.Sqrt(largoH * largoH + alto * alto);
        float rad = angulo * Mathf.Deg2Rad;
        Vector3 medio = new Vector3(0f, alto / 2f, (z0 + z1) / 2f);
        Vector3 normal = new Vector3(0f, Mathf.Cos(rad), -Mathf.Sin(rad));
        Vector3 centro = medio - normal * (grosor / 2f);
        Pieza("Rampa", PrimitiveType.Cube, e1, centro, new Vector3(ancho, grosor, largo), mMadera, true, new Vector3(-angulo, 0f, 0f));

        // Muros del perímetro (los bordes sin muro quedan abiertos: caída al vacío)
        Muro(paredes, "Muro_Baja_Oeste", new Vector3(-9.75f, 1f, 0f), new Vector3(0.5f, 2f, 20f));
        Muro(paredes, "Muro_Baja_Este", new Vector3(9.75f, 1f, 0f), new Vector3(0.5f, 2f, 20f));
        Muro(paredes, "Muro_Baja_Sur", new Vector3(0f, 1f, -9.75f), new Vector3(20f, 2f, 0.5f));
        Muro(paredes, "Muro_Baja_Norte_Izq", new Vector3(-7f, 1f, 9.75f), new Vector3(6f, 2f, 0.5f));
        Muro(paredes, "Muro_Baja_Norte_Der", new Vector3(7f, 1f, 9.75f), new Vector3(6f, 2f, 0.5f));
        Muro(paredes, "Muro_Alta_Oeste", new Vector3(-9.75f, 5f, 32f), new Vector3(0.5f, 2f, 20f));
        Muro(paredes, "Muro_Alta_Sur_Izq", new Vector3(-7f, 5f, 22.25f), new Vector3(6f, 2f, 0.5f));
        Muro(paredes, "Muro_Alta_Sur_Der", new Vector3(7f, 5f, 22.25f), new Vector3(6f, 2f, 0.5f));
        Muro(paredes, "Muro_Alta_Norte_Izq", new Vector3(-6.5f, 5f, 41.75f), new Vector3(7f, 2f, 0.5f));
        Muro(paredes, "Muro_Alta_Norte_Der", new Vector3(6.5f, 5f, 41.75f), new Vector3(7f, 2f, 0.5f));
        // (el lado ESTE de la plataforma alta queda abierto)

        // BARRERAS ESTÁTICAS: chicane en la plataforma baja y estrechamiento en la alta
        Muro(barreras, "Barrera_Baja_1", new Vector3(-4.5f, 1f, -2f), new Vector3(11f, 2f, 0.5f));
        Muro(barreras, "Barrera_Baja_2", new Vector3(4.5f, 1f, 3f), new Vector3(11f, 2f, 0.5f));
        Muro(barreras, "Estrechamiento_Izq", new Vector3(-6.25f, 5f, 31f), new Vector3(7.5f, 2f, 2f));
        Muro(barreras, "Estrechamiento_Der", new Vector3(6.25f, 5f, 31f), new Vector3(7.5f, 2f, 2f));
        Muro(barreras, "Bloque_Aspa_Izq", new Vector3(-7.5f, 5f, 36f), new Vector3(5f, 2f, 2f));
        Muro(barreras, "Bloque_Aspa_Der", new Vector3(7.5f, 5f, 36f), new Vector3(5f, 2f, 2f));

        // COMPUERTA que bloquea el paso al Escenario 2 (se abre con las monedas del Escenario 1)
        Transform compuerta = Vacio("Compuerta", raiz);
        compuerta.position = new Vector3(0f, 5.5f, 41.75f);
        compuerta.gameObject.AddComponent<Compuerta>();
        Pieza("Panel_Compuerta", PrimitiveType.Cube, compuerta, Vector3.zero, new Vector3(6f, 3f, 0.5f), mCompuerta);
    }

    // ------------------------------------------------------------ ESCENARIO 2: RUINAS DE BRUMA

    private static void ConstruirEscenario2(Transform raiz)
    {
        Transform e2 = Vacio("Escenario2_RuinasDeBruma", raiz);
        Transform suelo = Vacio("Suelo", e2);
        Transform barreras = Vacio("Barreras", e2);
        Transform deco = Vacio("Decoracion", e2);

        // Pasarela estrecha desde la compuerta hasta la arena
        Pieza("Pasarela", PrimitiveType.Cube, suelo, new Vector3(0f, 3.5f, 49f), new Vector3(3f, 1f, 14f), mPasarela);

        // Arena circular (geometría distinta al Escenario 1). Collider de malla para que calce con el disco
        GameObject arena = Pieza("Arena_Ruinas", PrimitiveType.Cylinder, suelo, new Vector3(0f, 3.5f, 70f), new Vector3(28f, 0.5f, 28f), mSueloRuina, false);
        MeshCollider mc = arena.AddComponent<MeshCollider>();
        mc.sharedMesh = arena.GetComponent<MeshFilter>().sharedMesh;

        // Pilares de las ruinas (barreras estáticas)
        Vector3[] pilares =
        {
            new Vector3(-6.5f, 5.5f, 63f), new Vector3(6.5f, 5.5f, 63f),
            new Vector3(-6.5f, 5.5f, 77f), new Vector3(6.5f, 5.5f, 77f)
        };
        for (int i = 0; i < pilares.Length; i++)
            Pieza("Pilar_" + (i + 1), PrimitiveType.Cube, barreras, pilares[i], new Vector3(1.4f, 3f, 1.4f), mRuina);

        // Eje decorativo en el centro de la arena (bajo el aspa)
        Pieza("Eje_Central", PrimitiveType.Cylinder, deco, new Vector3(0f, 4.4f, 70f), new Vector3(1f, 0.4f, 1f), mRuina, false);

        // Luces moradas para dar otra ambientación
        CrearLuzPuntual(deco, "LuzRuina_1", new Vector3(-9f, 8f, 66f), new Color(0.75f, 0.35f, 1f), 3f, 20f);
        CrearLuzPuntual(deco, "LuzRuina_2", new Vector3(9f, 8f, 74f), new Color(0.75f, 0.35f, 1f), 3f, 20f);

        // Braseros decorativos
        Vector3[] braseros = { new Vector3(-11.5f, 4.5f, 64f), new Vector3(11.5f, 4.5f, 64f),
                               new Vector3(-11.5f, 4.5f, 76f), new Vector3(11.5f, 4.5f, 76f) };
        for (int i = 0; i < braseros.Length; i++)
        {
            Pieza("Brasero_" + (i + 1), PrimitiveType.Cylinder, deco, braseros[i], new Vector3(0.6f, 0.5f, 0.6f), mRuina, false);
            Pieza("Llama_" + (i + 1), PrimitiveType.Sphere, deco, braseros[i] + new Vector3(0f, 0.7f, 0f), Vector3.one * 0.5f, mLuzFaro, false);
        }

        ConstruirFaro(deco, new Vector3(0f, 4f, 81f));

        // Mar decorativo bajo todo el nivel (sin collider)
        Pieza("Mar", PrimitiveType.Plane, raiz, new Vector3(0f, -7f, 45f), new Vector3(30f, 1f, 30f), mMar, false);
    }

    private static void ConstruirFaro(Transform padre, Vector3 posicion)
    {
        Transform faro = Vacio("Faro", padre);
        faro.position = posicion;

        Pieza("Base", PrimitiveType.Cylinder, faro, new Vector3(0f, 0.5f, 0f), new Vector3(4f, 0.5f, 4f), mPiedra, false);
        Pieza("Torre_1", PrimitiveType.Cylinder, faro, new Vector3(0f, 2.5f, 0f), new Vector3(3f, 1.5f, 3f), mFaroBlanco, false);
        Pieza("Torre_2", PrimitiveType.Cylinder, faro, new Vector3(0f, 5.5f, 0f), new Vector3(2.6f, 1.5f, 2.6f), mFaroRojo, false);
        Pieza("Torre_3", PrimitiveType.Cylinder, faro, new Vector3(0f, 8.5f, 0f), new Vector3(2.2f, 1.5f, 2.2f), mFaroBlanco, false);
        Pieza("Galeria", PrimitiveType.Cylinder, faro, new Vector3(0f, 10.2f, 0f), new Vector3(3.2f, 0.2f, 3.2f), mPiedra, false);
        Pieza("Lampara", PrimitiveType.Sphere, faro, new Vector3(0f, 11.2f, 0f), Vector3.one * 1.6f, mLuzFaro, false);
        Pieza("Techo", PrimitiveType.Cylinder, faro, new Vector3(0f, 12.15f, 0f), new Vector3(2f, 0.15f, 2f), mFaroRojo, false);
        Pieza("Punta", PrimitiveType.Sphere, faro, new Vector3(0f, 12.5f, 0f), Vector3.one * 0.5f, mOro, false);

        CrearLuzPuntual(faro, "LuzLampara", new Vector3(0f, 11.2f, 0f), new Color(1f, 0.9f, 0.5f), 3f, 18f);

        BoxCollider caja = faro.gameObject.AddComponent<BoxCollider>();
        caja.center = new Vector3(0f, 6.5f, 0f);
        caja.size = new Vector3(4f, 13f, 4f);
    }

    // ------------------------------------------------------------ OBSTÁCULOS DINÁMICOS

    private static void ConstruirObstaculos()
    {
        Transform raiz = Vacio("Obstaculos", null);
        Transform patrullas = Vacio("Patrullas", raiz);
        Transform giratorios = Vacio("Giratorios", raiz);

        // Escenario 1 (3 obstáculos dinámicos)
        CrearPatrulla(patrullas, "Guardian_E1_Baja", new Vector3(-7f, 0.6f, 6.8f), new Vector3(14f, 0f, 0f), 3.5f);
        CrearPatrulla(patrullas, "Guardian_E1_Alta", new Vector3(-8.5f, 4.6f, 27.5f), new Vector3(17f, 0f, 0f), 4.5f);
        CrearAspa(giratorios, "Aspa_E1", new Vector3(0f, 4.5f, 36f), 9f, 80f);

        // Escenario 2 (más difíciles: más rápidos y en una pasarela estrecha)
        CrearAspa(giratorios, "Aspa_E2_Pasarela", new Vector3(0f, 4.5f, 49f), 3.6f, 110f);
        CrearAspa(giratorios, "Aspa_E2_Arena", new Vector3(0f, 4.5f, 70f), 12f, 70f);
        CrearPatrulla(patrullas, "Guardian_E2_A", new Vector3(-11f, 4.6f, 66f), new Vector3(22f, 0f, 0f), 5.5f);
        CrearPatrulla(patrullas, "Guardian_E2_B", new Vector3(11f, 4.6f, 74f), new Vector3(-22f, 0f, 0f), 5f);
    }

    private static void CrearPatrulla(Transform padre, string nombre, Vector3 pos, Vector3 desplazamiento, float velocidad)
    {
        GameObject g = Instanciar(pPatrulla, padre, nombre, pos);
        ObstaculoPatrulla p = g.GetComponent<ObstaculoPatrulla>();
        p.desplazamiento = desplazamiento;
        p.velocidad = velocidad;
        Registrar(p);
    }

    private static void CrearAspa(Transform padre, string nombre, Vector3 pos, float largo, float velocidadY)
    {
        GameObject g = Instanciar(pAspa, padre, nombre, pos);
        g.transform.localScale = new Vector3(largo, 0.5f, 0.6f);
        Registrar(g.transform);
        ObstaculoGiratorio a = g.GetComponent<ObstaculoGiratorio>();
        a.velocidadGiro = new Vector3(0f, velocidadY, 0f);
        Registrar(a);
    }

    // ------------------------------------------------------------ CHECKPOINTS

    private static void ColocarCheckpoints()
    {
        Transform raiz = Vacio("Checkpoints", null);
        CrearCheckpoint(raiz, "Checkpoint_2_PlataformaAlta", new Vector3(0f, 4f, 24.2f), "Checkpoint guardado: plataforma alta");
        CrearCheckpoint(raiz, "Checkpoint_3_Escenario2", new Vector3(0f, 4f, 44.2f), "¡Escenario 2! Checkpoint actualizado");
        CrearCheckpoint(raiz, "Checkpoint_4_Arena", new Vector3(0f, 4f, 58f), "Checkpoint guardado: arena de las ruinas");
    }

    private static void CrearCheckpoint(Transform padre, string nombre, Vector3 pos, string mensaje)
    {
        GameObject g = Instanciar(pCheckpoint, padre, nombre, pos);
        Checkpoint c = g.GetComponent<Checkpoint>();
        c.mensaje = mensaje;
        Registrar(c);
    }

    // ------------------------------------------------------------ MONEDAS Y BONUS

    private static void ColocarColeccionables()
    {
        Transform raiz = Vacio("Coleccionables", null);
        Transform m1 = Vacio("Monedas_Escenario1", raiz);
        Transform m2 = Vacio("Monedas_Escenario2", raiz);
        Transform bonus = Vacio("BonusTiempo", raiz);

        Vector3[] monedasE1 =
        {
            new Vector3(-7f, 1f, -6f), new Vector3(7f, 1f, -6f), new Vector3(7f, 1f, 0.5f),
            new Vector3(-7f, 1f, 4.5f), new Vector3(7f, 1f, 8.8f),
            new Vector3(0f, 2f, 13f), new Vector3(0f, 4f, 19f),
            new Vector3(-6f, 5f, 24.5f), new Vector3(6f, 5f, 24.5f), new Vector3(0f, 5f, 33.3f),
            new Vector3(-6f, 5f, 39f), new Vector3(6f, 5f, 39f)
        };
        for (int i = 0; i < monedasE1.Length; i++) CrearMoneda(m1, "Moneda_E1_" + (i + 1).ToString("00"), monedasE1[i], 1);

        Vector3[] monedasE2 =
        {
            new Vector3(0f, 5f, 46.5f),
            new Vector3(-10f, 5f, 62f), new Vector3(10f, 5f, 62f),
            new Vector3(-11f, 5f, 72f), new Vector3(11f, 5f, 72f),
            new Vector3(-6f, 5f, 80f), new Vector3(6f, 5f, 80f),
            new Vector3(0f, 5f, 63.5f), new Vector3(0f, 5f, 76.5f)
        };
        for (int i = 0; i < monedasE2.Length; i++) CrearMoneda(m2, "Moneda_E2_" + (i + 1).ToString("00"), monedasE2[i], 2);

        // Bonificadores de tiempo (+15 s): 3 en total
        Vector3[] bonuses = { new Vector3(8.5f, 5f, 40f), new Vector3(0f, 5f, 52.5f), new Vector3(9f, 5f, 70f) };
        for (int i = 0; i < bonuses.Length; i++)
            Instanciar(pBonus, bonus, "BonusTiempo_" + (i + 1).ToString("00"), bonuses[i]);
    }

    private static void CrearMoneda(Transform padre, string nombre, Vector3 pos, int escenario)
    {
        GameObject g = Instanciar(pMoneda, padre, nombre, pos);
        Moneda m = g.GetComponent<Moneda>();
        m.escenario = escenario;
        Registrar(m);
    }

    // ------------------------------------------------------------ JUGADOR, CÁMARA, LUZ, MÚSICA

    private static GameObject CrearJugador()
    {
        GameObject jug = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        jug.name = "Jugador";
        jug.tag = "Player";
        jug.transform.position = new Vector3(0f, 0.55f, -6f);
        jug.GetComponent<MeshRenderer>().sharedMaterial = mNox;

        Rigidbody rb = jug.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        Movimiento mov = jug.AddComponent<Movimiento>();
        mov.sonidoSalto = CargarAudio("sfx_jump");
        jug.AddComponent<Recolector>();

        AudioSource fuente = jug.GetComponent<AudioSource>();
        if (fuente == null) fuente = jug.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        return jug;
    }

    private static void CrearCamara(Transform jugador)
    {
        GameObject camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        Camera cam = camGO.AddComponent<Camera>();
        camGO.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColorNiebla;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 300f;

        camGO.transform.position = jugador.position + new Vector3(0f, 9f, -9f);
        camGO.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        camGO.AddComponent<CamaraController>().jugador = jugador;
    }

    private static void CrearLuzDireccional()
    {
        GameObject go = new GameObject("Directional Light");
        Light luz = go.AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.color = new Color(0.78f, 0.86f, 1f);
        luz.intensity = 1.2f;
        luz.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        RenderSettings.sun = luz;
    }

    private static void CrearMusica()
    {
        GameObject go = new GameObject("Musica");
        AudioSource fuente = go.AddComponent<AudioSource>();
        fuente.clip = CargarAudio("bgm_level");
        fuente.loop = true;
        fuente.volume = 0.35f;
        fuente.spatialBlend = 0f;
        fuente.playOnAwake = true;
    }

    private static void CrearLuzPuntual(Transform padre, string nombre, Vector3 pos, Color color, float intensidad, float rango)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensidad;
        l.range = rango;
    }

    // ------------------------------------------------------------ INTERFAZ (TextMeshPro) + MANAGER

    private static void CrearInterfazYManager(GameObject jugador)
    {
        // --- JuegoManager
        GameObject mgrGO = new GameObject("JuegoManager");
        AudioSource audio = mgrGO.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        JuegoManager mgr = mgrGO.AddComponent<JuegoManager>();
        mgr.jugador = jugador.GetComponent<Movimiento>();
        mgr.compuerta = Object.FindFirstObjectByType<Compuerta>(FindObjectsInactive.Include);
        mgr.sonidoMoneda = CargarAudio("sfx_pickup");
        mgr.sonidoBonus = CargarAudio("sfx_bounce");
        mgr.sonidoDanio = CargarAudio("sfx_hurt");
        mgr.sonidoCheckpoint = CargarAudio("sfx_checkpoint");
        mgr.sonidoCompuerta = CargarAudio("sfx_door");
        mgr.sonidoVictoria = CargarAudio("sfx_checkpoint");
        mgr.sonidoDerrota = CargarAudio("sfx_hurt");

        jugador.GetComponent<Movimiento>().manager = mgr;
        jugador.GetComponent<Recolector>().manager = mgr;

        // --- EventSystem (necesario para que el botón responda al clic)
        GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif

        // --- Canvas (se adapta a cualquier resolución)
        GameObject canvasGO = new GameObject("Canvas_HUD");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler escalador = canvasGO.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        Transform c = canvasGO.transform;

        Color fondo = new Color(0f, 0f, 0f, 0.45f);

        // Monedas + compuerta (arriba a la izquierda)
        RectTransform pM = CrearPanel(c, "Panel_Monedas", fondo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(760f, 120f));
        mgr.textoMonedas = CrearTMP(pM, "Texto_Monedas", "Monedas: 0 / 0", 46, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -8f), new Vector2(720f, 60f), Color.white, true);
        mgr.textoCompuerta = CrearTMP(pM, "Texto_Compuerta", "Compuerta cerrada", 28, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -70f), new Vector2(720f, 40f), new Color(1f, 0.85f, 0.4f), false);

        // Tiempo (arriba al centro)
        RectTransform pT = CrearPanel(c, "Panel_Tiempo", fondo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(420f, 80f));
        mgr.textoTiempo = CrearTMP(pT, "Texto_Tiempo", "Tiempo: 03:00", 48, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 70f), Color.white, true);

        // Vidas (arriba a la derecha)
        RectTransform pV = CrearPanel(c, "Panel_Vidas", fondo, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(300f, 80f));
        mgr.textoVidas = CrearTMP(pV, "Texto_Vidas", "Vidas: 3", 48, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 70f), new Color(1f, 0.55f, 0.6f), true);

        // Avisos en pantalla (debajo del reloj)
        mgr.textoAviso = CrearTMP(c, "Texto_Aviso", "", 42, TextAlignmentOptions.Top,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1500f, 120f), new Color(1f, 0.95f, 0.5f), true);

        // Controles (abajo a la izquierda)
        CrearTMP(c, "Texto_Controles", "WASD / Flechas: mover   |   Espacio: saltar   |   Shift: correr", 28, TextAlignmentOptions.BottomLeft,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(25f, 20f), new Vector2(1400f, 50f), Color.white, false);

        // --- Paneles de fin de partida (ocultos al empezar)
        TMP_Text resumenV;
        mgr.panelVictoria = CrearPanelFin(c, mgr, "Panel_Victoria", "¡VICTORIA!", new Color(1f, 0.9f, 0.3f), out resumenV);
        mgr.resumenVictoria = resumenV;
        TMP_Text resumenD;
        mgr.panelDerrota = CrearPanelFin(c, mgr, "Panel_Derrota", "DERROTA", new Color(1f, 0.35f, 0.3f), out resumenD);
        mgr.resumenDerrota = resumenD;
        mgr.panelVictoria.SetActive(false);
        mgr.panelDerrota.SetActive(false);
    }

    private static GameObject CrearPanelFin(Transform canvas, JuegoManager mgr, string nombre, string titulo,
                                            Color colorTitulo, out TMP_Text resumen)
    {
        GameObject panel = new GameObject(nombre, typeof(RectTransform));
        panel.transform.SetParent(canvas, false);
        RectTransform rt = (RectTransform)panel.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image fondo = panel.AddComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.80f);

        CrearTMP(panel.transform, "Titulo", titulo, 120, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1500f, 170f), colorTitulo, true);

        resumen = CrearTMP(panel.transform, "Resumen", "", 50, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1300f, 330f), Color.white, false);

        // Botón REINICIAR PARTIDA
        GameObject botonGO = new GameObject("Boton_Reiniciar", typeof(RectTransform));
        botonGO.transform.SetParent(panel.transform, false);
        RectTransform brt = (RectTransform)botonGO.transform;
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -250f);
        brt.sizeDelta = new Vector2(620f, 120f);
        Image imgBoton = botonGO.AddComponent<Image>();
        imgBoton.color = new Color(0.15f, 0.55f, 0.85f);
        Button boton = botonGO.AddComponent<Button>();
        boton.targetGraphic = imgBoton;
        UnityEventTools.AddPersistentListener(boton.onClick, mgr.Reiniciar);

        TextMeshProUGUI etiqueta = CrearTMP(botonGO.transform, "Texto_Boton", "REINICIAR PARTIDA", 48, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 100f), Color.white, true);
        etiqueta.raycastTarget = false;
        return panel;
    }

    private static RectTransform CrearPanel(Transform padre, string nombre, Color color, Vector2 ancla, Vector2 pivote,
                                            Vector2 pos, Vector2 tam)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static TextMeshProUGUI CrearTMP(Transform padre, string nombre, string texto, float tamano,
                                            TextAlignmentOptions alineacion, Vector2 ancla, Vector2 pivote,
                                            Vector2 pos, Vector2 tam, Color color, bool negrita)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = texto;
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.color = color;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (negrita) t.fontStyle = FontStyles.Bold;
        return t;
    }

    // ------------------------------------------------------------ UTILIDADES

    private static Transform Vacio(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre);
        if (padre != null) go.transform.SetParent(padre, false);
        return go.transform;
    }

    private static void Muro(Transform padre, string nombre, Vector3 pos, Vector3 escala)
    {
        Pieza(nombre, PrimitiveType.Cube, padre, pos, escala, mPiedra);
    }

    private static GameObject Pieza(string nombre, PrimitiveType tipo, Transform padre, Vector3 pos,
                                    Vector3 escala, Material material, bool conCollider = true, Vector3? rotacion = null)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        if (padre != null) go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        if (rotacion.HasValue) go.transform.localEulerAngles = rotacion.Value;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;

        if (!conCollider)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        return go;
    }

    private static GameObject Instanciar(GameObject prefab, Transform padre, string nombre, Vector3 pos)
    {
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        g.name = nombre;
        g.transform.position = pos;
        Registrar(g.transform);
        return g;
    }

    // Asegura que los cambios hechos por script en una instancia de prefab se guarden en la escena
    private static void Registrar(Object objeto)
    {
        EditorUtility.SetDirty(objeto);
        PrefabUtility.RecordPrefabInstancePropertyModifications(objeto);
    }

    private static AudioClip CargarAudio(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + nombre + ".wav");
    }

    private static void AsegurarTag(string tag)
    {
        foreach (string t in UnityEditorInternal.InternalEditorUtility.tags)
        {
            if (t == tag) return;
        }
        UnityEditorInternal.InternalEditorUtility.AddTag(tag);
    }
}
#endif
