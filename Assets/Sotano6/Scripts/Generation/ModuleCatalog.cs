using UnityEngine;

namespace Sotano6.Generation
{
    public enum ModuleShape
    {
        DeadEnd,  // abierto solo al N
        Straight, // abierto N y S
        Corner,   // abierto N y E
        T,        // abierto N, E y W (cerrado al S)
        Cross     // abierto en los cuatro lados
    }

    /// <summary>
    /// Kit de piezas de un bioma. Los artistas crean uno por bioma (clic derecho → Create → Sótano 6 → Kit de bioma)
    /// y asignan sus FBX. Si una pieza falta, el generador usa paredes provisionales.
    ///
    /// Reglas de las piezas: celda de 4 × 4 m, techo a 3 m, pivote en el centro de la celda a nivel del suelo,
    /// orientadas como su forma "canónica" de abajo (N = +Z).
    /// </summary>
    [CreateAssetMenu(menuName = "Sótano 6/Kit de bioma", fileName = "Kit_Bioma")]
    public class ModuleCatalog : ScriptableObject
    {
        [Header("Piezas (forma canónica, N = +Z)")]
        public GameObject[] deadEnd;
        public GameObject[] straight;
        public GameObject[] corner;
        public GameObject[] tJunction;
        public GameObject[] cross;

        [Header("Materiales provisionales (si no hay piezas)")]
        public Material wall;
        public Material floor;
        public Material ceiling;

        [Header("Ambiente")]
        public Color ambient = new Color(0.16f, 0.145f, 0.09f);
        public Color fog = new Color(0.05f, 0.045f, 0.02f);
        [Range(0f, 0.2f)] public float fogDensity = 0.045f;
        public Color lampColor = new Color(1f, 0.93f, 0.65f);

        public GameObject[] Get(ModuleShape shape)
        {
            switch (shape)
            {
                case ModuleShape.DeadEnd: return deadEnd;
                case ModuleShape.Straight: return straight;
                case ModuleShape.Corner: return corner;
                case ModuleShape.T: return tJunction;
                default: return cross;
            }
        }

        /// <summary>Devuelve la forma de una celda y cuántos grados (en Y) hay que girar la pieza canónica.</summary>
        public static bool Classify(Dir open, out ModuleShape shape, out float yaw)
        {
            shape = ModuleShape.Cross;
            yaw = 0f;
            Dir canonical;
            switch (DirUtil.Count(open))
            {
                case 1:
                    shape = ModuleShape.DeadEnd;
                    canonical = Dir.N;
                    break;
                case 2:
                    bool straight = open == (Dir.N | Dir.S) || open == (Dir.E | Dir.W);
                    shape = straight ? ModuleShape.Straight : ModuleShape.Corner;
                    canonical = straight ? (Dir.N | Dir.S) : (Dir.N | Dir.E);
                    break;
                case 3:
                    shape = ModuleShape.T;
                    canonical = Dir.N | Dir.E | Dir.W;
                    break;
                case 4:
                    shape = ModuleShape.Cross;
                    return true;
                default:
                    return false;
            }

            var m = canonical;
            for (int k = 0; k < 4; k++)
            {
                if (m == open)
                {
                    yaw = 90f * k;
                    return true;
                }
                m = DirUtil.RotateCW(m);
            }
            return false;
        }
    }
}
