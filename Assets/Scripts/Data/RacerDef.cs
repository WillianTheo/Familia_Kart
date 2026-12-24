using UnityEngine;

namespace KartFamilia
{
    public enum PilotKind { Human, Cat }

    /// <summary>Definicao de um piloto da familia: atributos e aparencia.</summary>
    public class RacerDef
    {
        public string Name;
        public int Vel, Ace, Dir, Peso; // todos somam 28
        public Color KartColor;
        public Color SkinColor;
        public Color HairColor;
        public Color ShirtColor;
        public PilotKind Kind;
        public bool BigBeard;      // Willian
        public bool ThinBeard;     // Ellyan
        public bool Glasses;       // Jose e Vaine
        public bool Beanie;        // Gabi
        public bool LongHair;      // Andrielly, Eduarda, Vaine, Tom
        public bool PurpleStreaks; // Vaine
        public bool GreyStreaks;   // Jose
        public Color PatchColor;   // manchas dos gatos (Mimita/Luna)
        public Color EyeColor;

        public float TopSpeed { get { return 26f * (0.94f + Vel * 0.012f); } }
        public float Acceleration { get { return 13f * (0.88f + Ace * 0.025f); } }
        public float Handling { get { return 0.88f + Dir * 0.025f; } }
        public float Mass { get { return 0.75f + Peso * 0.06f; } }
    }

    public static class Roster
    {
        static Color C(float r, float g, float b) { return new Color(r, g, b); }

        public static readonly RacerDef[] All = new RacerDef[]
        {
            new RacerDef { Name="Willian", Vel=7,Ace=7,Dir=7,Peso=7, Kind=PilotKind.Human, BigBeard=true,
                KartColor=C(0.15f,0.45f,0.95f), SkinColor=C(0.92f,0.72f,0.55f), HairColor=C(0.16f,0.10f,0.06f), ShirtColor=C(0.15f,0.45f,0.95f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Andrielly", Vel=7,Ace=7,Dir=8,Peso=6, Kind=PilotKind.Human, LongHair=true,
                KartColor=C(0.95f,0.35f,0.65f), SkinColor=C(0.95f,0.76f,0.60f), HairColor=C(0.36f,0.20f,0.10f), ShirtColor=C(0.95f,0.35f,0.65f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Gabi", Vel=8,Ace=6,Dir=6,Peso=8, Kind=PilotKind.Human, Beanie=true,
                KartColor=C(0.15f,0.15f,0.18f), SkinColor=C(0.90f,0.70f,0.52f), HairColor=C(0.10f,0.07f,0.05f), ShirtColor=C(0.25f,0.25f,0.30f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Tom", Vel=6,Ace=8,Dir=9,Peso=5, Kind=PilotKind.Human, LongHair=true,
                KartColor=C(0.45f,0.85f,0.30f), SkinColor=C(0.95f,0.78f,0.62f), HairColor=C(0.30f,0.17f,0.08f), ShirtColor=C(0.45f,0.85f,0.30f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Guri", Vel=7,Ace=8,Dir=8,Peso=5, Kind=PilotKind.Cat,
                KartColor=C(0.20f,0.55f,0.75f), SkinColor=C(0.55f,0.57f,0.60f), HairColor=C(0.55f,0.57f,0.60f), ShirtColor=C(0.20f,0.55f,0.75f), PatchColor=C(0.55f,0.57f,0.60f), EyeColor=C(0.98f,0.80f,0.15f) },
            new RacerDef { Name="Mimita", Vel=9,Ace=7,Dir=6,Peso=6, Kind=PilotKind.Cat,
                KartColor=C(0.90f,0.50f,0.15f), SkinColor=C(0.08f,0.08f,0.09f), HairColor=C(0.08f,0.08f,0.09f), ShirtColor=C(0.90f,0.50f,0.15f), PatchColor=C(0.92f,0.55f,0.20f), EyeColor=C(0.98f,0.80f,0.15f) },
            new RacerDef { Name="Luna", Vel=7,Ace=7,Dir=9,Peso=5, Kind=PilotKind.Cat,
                KartColor=C(0.55f,0.80f,0.95f), SkinColor=C(0.62f,0.64f,0.67f), HairColor=C(0.62f,0.64f,0.67f), ShirtColor=C(0.55f,0.80f,0.95f), PatchColor=C(0.96f,0.96f,0.96f), EyeColor=C(0.98f,0.80f,0.15f) },
            new RacerDef { Name="Gaia", Vel=6,Ace=9,Dir=8,Peso=5, Kind=PilotKind.Cat,
                KartColor=C(0.98f,0.80f,0.15f), SkinColor=C(0.05f,0.05f,0.06f), HairColor=C(0.05f,0.05f,0.06f), ShirtColor=C(0.98f,0.80f,0.15f), PatchColor=C(0.05f,0.05f,0.06f), EyeColor=C(0.98f,0.80f,0.15f) },
            new RacerDef { Name="Jose", Vel=7,Ace=6,Dir=7,Peso=8, Kind=PilotKind.Human, Glasses=true, GreyStreaks=true,
                KartColor=C(0.55f,0.35f,0.20f), SkinColor=C(0.90f,0.70f,0.52f), HairColor=C(0.08f,0.08f,0.08f), ShirtColor=C(0.55f,0.35f,0.20f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Vaine", Vel=6,Ace=7,Dir=9,Peso=6, Kind=PilotKind.Human, Glasses=true, LongHair=true, PurpleStreaks=true,
                KartColor=C(0.85f,0.40f,0.75f), SkinColor=C(0.94f,0.74f,0.58f), HairColor=C(0.78f,0.78f,0.80f), ShirtColor=C(0.85f,0.40f,0.75f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Eduarda", Vel=7,Ace=8,Dir=7,Peso=6, Kind=PilotKind.Human, LongHair=true,
                KartColor=C(0.75f,0.30f,0.85f), SkinColor=C(0.93f,0.73f,0.56f), HairColor=C(0.22f,0.12f,0.06f), ShirtColor=C(0.75f,0.30f,0.85f), EyeColor=C(0.1f,0.1f,0.1f) },
            new RacerDef { Name="Ellyan", Vel=8,Ace=7,Dir=6,Peso=7, Kind=PilotKind.Human, ThinBeard=true,
                KartColor=C(0.25f,0.35f,0.95f), SkinColor=C(0.91f,0.71f,0.53f), HairColor=C(0.12f,0.08f,0.05f), ShirtColor=C(0.25f,0.35f,0.95f), EyeColor=C(0.1f,0.1f,0.1f) },
        };
    }

    public enum Difficulty { Cc50 = 50, Cc100 = 100, Cc150 = 150 }

    public struct DifficultyParams
    {
        public float AiPace;        // multiplicador de velocidade da IA
        public float AiSkill;       // linhas/erros
        public float RubberBehind;  // teto do elastico quando a IA esta atras
        public float RubberAhead;   // alivio quando a IA esta na frente
        public float ItemAggression;
    }

    public static class Difficulties
    {
        public static DifficultyParams Get(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Cc50:
                    return new DifficultyParams { AiPace = 0.90f, AiSkill = 0.55f, RubberBehind = 1.05f, RubberAhead = 0.935f, ItemAggression = 0.4f };
                case Difficulty.Cc150:
                    return new DifficultyParams { AiPace = 1.03f, AiSkill = 1.0f, RubberBehind = 1.15f, RubberAhead = 0.915f, ItemAggression = 1.0f };
                default:
                    return new DifficultyParams { AiPace = 0.97f, AiSkill = 0.8f, RubberBehind = 1.10f, RubberAhead = 0.925f, ItemAggression = 0.7f };
            }
        }
    }
}
