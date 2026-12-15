using Sotano6.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    public enum Perk { KnowsHouse, LongSprint, SilentSteps, Strong, Technician, Intuition }

    /// <summary>Integrante del Club Misterio que se puede elegir. Stats del 1 al 5.</summary>
    public class CharacterDef
    {
        public string Id;
        public string Name;
        public int Speed, Stealth, Stamina, Battery, Strength;
        public Perk Perk;
        public string PerkName;
        public string PerkText;
        /// <summary>Escapes necesarios para desbloquearlo (0 = desde el principio).</summary>
        public int UnlockEscapes;

        /// <summary>Objetos que puede llevar a la vez.</summary>
        public int Slots => Strength >= 4 ? 2 : 1;
    }

    /// <summary>Los integrantes y cómo sus stats cambian al jugador.</summary>
    [AutoStaticsCleanup]
    public static partial class Characters
    {
        // Sin readonly y con "new CharacterDef[]" explícito: el generador de AutoStaticsCleanup
        // no admite un readonly con inicializador ni la forma corta "= { ... }".
        public static CharacterDef[] All = new CharacterDef[]
        {
            new CharacterDef { Id = "fede", Name = "Fede", Speed = 3, Stealth = 3, Stamina = 3, Battery = 3, Strength = 3,
                Perk = Perk.KnowsHouse, PerkName = "Conoce la casa", PerkText = "Siempre sabe en qué cuarto está y dónde quedaron las cosas que soltó." },
            new CharacterDef { Id = "ian", Name = "Ian Lucas", Speed = 5, Stealth = 2, Stamina = 3, Battery = 2, Strength = 2,
                Perk = Perk.LongSprint, PerkName = "Sprint largo", PerkText = "Corre más rápido y se cansa menos al correr." },
            new CharacterDef { Id = "ivan", Name = "Iván", Speed = 3, Stealth = 3, Stamina = 2, Battery = 5, Strength = 2,
                Perk = Perk.Technician, PerkName = "Técnico", PerkText = "Su linterna dura el doble." },
            new CharacterDef { Id = "oscar", Name = "Óscar", Speed = 2, Stealth = 5, Stamina = 3, Battery = 3, Strength = 2, UnlockEscapes = 1,
                Perk = Perk.SilentSteps, PerkName = "Pasos silenciosos", PerkText = "Casi no hace ruido al caminar ni al abrir puertas." },
            new CharacterDef { Id = "boom", Name = "Boom", Speed = 2, Stealth = 2, Stamina = 4, Battery = 2, Strength = 5, UnlockEscapes = 2,
                Perk = Perk.Strong, PerkName = "Fuerza", PerkText = "Carga 2 objetos a la vez." },
            new CharacterDef { Id = "arenovitz", Name = "Arenovitz", Speed = 3, Stealth = 4, Stamina = 2, Battery = 3, Strength = 2, UnlockEscapes = 3,
                Perk = Perk.Intuition, PerkName = "Intuición", PerkText = "Siente cuando el payaso está cerca, aunque no lo vea." },
        };

        const string EscapesKey = "sotano6_escapes";

        public static int Escapes => PlayerPrefs.GetInt(EscapesKey, 0);

        public static void AddEscape()
        {
            PlayerPrefs.SetInt(EscapesKey, Escapes + 1);
            PlayerPrefs.Save();
        }

        public static bool Unlocked(CharacterDef c) => Escapes >= c.UnlockEscapes;

        public static CharacterDef Get(string id)
        {
            foreach (var c in All) if (c.Id == id) return c;
            return All[0];
        }

        // Valores originales del jugador, para volver a ellos fuera del modo escape.
        static bool _saved;
        static float _walk, _run, _crouch, _staminaDrain, _breathDrain, _batteryDrain, _walkNoise, _runNoise;

        public static bool Applied { get; private set; }

        /// <summary>Cada punto por encima o por debajo de 3 cambia el valor en este porcentaje.</summary>
        static float Mul(int stat, float perPoint) => 1f + (stat - 3) * perPoint;

        public static void Apply(PlayerController p, CharacterDef c)
        {
            if (p == null || c == null) return;
            if (!_saved)
            {
                _walk = p.walkSpeed; _run = p.runSpeed; _crouch = p.crouchSpeed;
                _staminaDrain = p.staminaDrain; _breathDrain = p.breathDrain; _batteryDrain = p.batteryDrain;
                _walkNoise = p.walkNoise; _runNoise = p.runNoise;
                _saved = true;
            }

            float speed = Mul(c.Speed, 0.08f);
            p.walkSpeed = _walk * speed;
            p.runSpeed = _run * speed * (c.Perk == Perk.LongSprint ? 1.06f : 1f);
            p.crouchSpeed = _crouch * speed;

            float noise = Mul(c.Stealth, -0.15f);
            p.walkNoise = _walkNoise * noise;
            p.runNoise = _runNoise * noise;

            float stamina = Mul(c.Stamina, -0.15f);
            p.staminaDrain = _staminaDrain * stamina * (c.Perk == Perk.LongSprint ? 0.85f : 1f);
            p.breathDrain = _breathDrain * stamina;

            p.batteryDrain = _batteryDrain * Mul(c.Battery, -0.15f) * (c.Perk == Perk.Technician ? 0.5f : 1f);
            Applied = true;
        }

        public static void Restore(PlayerController p)
        {
            if (!_saved || p == null) return;
            p.walkSpeed = _walk; p.runSpeed = _run; p.crouchSpeed = _crouch;
            p.staminaDrain = _staminaDrain; p.breathDrain = _breathDrain; p.batteryDrain = _batteryDrain;
            p.walkNoise = _walkNoise; p.runNoise = _runNoise;
            Applied = false;
        }

        /// <summary>Ruido de puertas y objetos según el sigilo (1 = normal).</summary>
        public static float NoiseFactor(CharacterDef c) => c == null ? 1f : Mul(c.Stealth, -0.15f);
    }
}
