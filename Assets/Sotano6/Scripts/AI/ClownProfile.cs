using Sotano6.Core;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>Valores de un payaso. Se crea uno por payaso (Create → Sótano 6 → Perfil de payaso).</summary>
    [CreateAssetMenu(menuName = "Sótano 6/Perfil de payaso", fileName = "Payaso_")]
    public class ClownProfile : ScriptableObject
    {
        public string displayName = "Duffy";
        [Tooltip("Modelo del payaso. Si está vacío se usa uno provisional.")]
        public GameObject model;
        public Color placeholderColor = new Color(0.85f, 0.1f, 0.12f);

        [Header("Velocidades (m/s)")]
        public float patrolSpeed = 1.8f;
        public float investigateSpeed = 2.8f;
        public float chaseSpeed = 5.2f;
        [Tooltip("Grados por segundo.")]
        public float turnSpeed = 150f;
        [Tooltip("Fracción de la velocidad cuando tiene que girar mucho. Bajo = muy lento en las esquinas.")]
        [Range(0.05f, 1f)] public float cornerSpeedFactor = 0.3f;

        [Header("Sentidos")]
        public float sightRange = 13f;
        public float flashlightBonus = 8f;
        public float sightHalfAngle = 65f;
        public float loseSightTime = 3f;
        public int searchHops = 4;
        public float alertRadius = 16f;
        public float catchDistance = 1.1f;

        /// <summary>Duffy: perseguidor básico, rápido en recta y lento al doblar.</summary>
        public static ClownProfile CreateDuffy()
        {
            var p = CreateInstance<ClownProfile>();
            p.name = "Duffy";
            return p;
        }

        /// <summary>Crea el payaso en la escena (modelo del perfil o figura provisional).</summary>
        public GameObject Spawn(Vector3 position, Transform parent)
        {
            GameObject go;
            if (model != null)
            {
                go = Instantiate(model, position, Quaternion.identity, parent);
                // La vista del payaso sale de su cabeza: sus propios colliders la taparían.
                foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            }
            else
            {
                go = new GameObject(displayName);
                go.transform.SetParent(parent, false);
                go.transform.position = position;
                var body = Placeholder.Mat("clown_" + displayName, placeholderColor);
                var white = Placeholder.Mat("clown_face", new Color(0.95f, 0.93f, 0.9f));
                var red = Placeholder.Mat("clown_nose", Color.red, new Color(1.2f, 0f, 0f));
                var black = Placeholder.Mat("clown_eye", Color.black);
                Placeholder.Shape(PrimitiveType.Capsule, "Cuerpo", go.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 0.95f, 0.5f), body);
                Placeholder.Shape(PrimitiveType.Sphere, "Cabeza", go.transform, new Vector3(0f, 1.95f, 0f), new Vector3(0.5f, 0.55f, 0.5f), white);
                Placeholder.Shape(PrimitiveType.Sphere, "Nariz", go.transform, new Vector3(0f, 1.92f, 0.26f), Vector3.one * 0.13f, red);
                Placeholder.Shape(PrimitiveType.Sphere, "OjoI", go.transform, new Vector3(-0.1f, 2.05f, 0.22f), Vector3.one * 0.07f, black);
                Placeholder.Shape(PrimitiveType.Sphere, "OjoD", go.transform, new Vector3(0.1f, 2.05f, 0.22f), Vector3.one * 0.07f, black);
            }
            go.name = displayName;
            return go;
        }
    }
}
