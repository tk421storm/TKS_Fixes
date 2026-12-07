using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

//self-contained so it can move to its own mod: nothing here depends on tksFixes
namespace TKS_LaunchCrewSkills
{
    //the "Team skills" box from the starting pawns page, for any group of pawns: each skill shows the best pawn's level and
    //passion, and hovering it names that pawn. Vanilla's version only reads the starting pawns, so this redoes its grid.
    public static class CrewSkillsWidget
    {
        private const float HeaderHeight = 28f;
        private const float RowHeight = 24f;
        private const float RowSpacing = 3f;
        private const float BottomGap = 10f;

        //SkillUI only measures its label column when it draws a whole skill list; without that the labels overlap the bars
        private static readonly AccessTools.FieldRef<float> levelLabelWidth =
            AccessTools.StaticFieldRefAccess<float>(AccessTools.Field(typeof(SkillUI), "levelLabelWidth"));

        private static readonly List<SkillDef> tmpSkills = new List<SkillDef>();

        public static float Height(int columns)
        {
            int rows = Mathf.CeilToInt(VisibleSkills().Count / (float)columns);
            return HeaderHeight + rows * (RowHeight + RowSpacing) + BottomGap;
        }

        //draws at the top of rect and returns the height used (0 when nobody in pawns has skills)
        public static float Draw(Rect rect, IEnumerable<Pawn> pawns, int columns)
        {
            List<Pawn> crew = new List<Pawn>();
            foreach (Pawn pawn in pawns)
            {
                if (pawn?.skills != null && !pawn.DevelopmentalStage.Baby())
                {
                    crew.Add(pawn);
                }
            }
            if (crew.Count == 0)
            {
                return 0f;
            }

            MeasureLabels();
            List<SkillDef> skills = VisibleSkills();
            int perColumn = Mathf.CeilToInt(skills.Count / (float)columns);
            float columnWidth = rect.width / columns;

            Widgets.Label(new Rect(rect.x, rect.y, rect.width, HeaderHeight), "TKS_LaunchCrewSkills_Header".Translate());
            float top = rect.y + HeaderHeight;

            for (int i = 0; i < skills.Count; i++)
            {
                Rect cell = new Rect(
                    rect.x + columnWidth * (i / perColumn),
                    top + (RowHeight + RowSpacing) * (i % perColumn),
                    columnWidth - 4f,
                    RowHeight);
                Pawn best = BestOwner(crew, skills[i]);
                string name = best.Name != null ? best.Name.ToString() : best.LabelCap.ToString();
                SkillUI.DrawSkill(best.skills.GetSkill(skills[i]), cell.Rounded(), SkillUI.SkillDrawMode.Menu,
                    name.Colorize(ColoredText.TipSectionTitleColor));
            }

            return Height(columns);
        }

        //same rule as vanilla's FindBestSkillOwner: highest level, then strongest passion, skipping anyone who can't do it
        public static Pawn BestOwner(List<Pawn> pawns, SkillDef skill)
        {
            Pawn best = pawns[0];
            SkillRecord bestRecord = best.skills.GetSkill(skill);
            for (int i = 1; i < pawns.Count; i++)
            {
                SkillRecord record = pawns[i].skills.GetSkill(skill);
                if (!record.TotallyDisabled && (bestRecord.TotallyDisabled || record.Level > bestRecord.Level
                    || (record.Level == bestRecord.Level && (int)record.passion > (int)bestRecord.passion)))
                {
                    best = pawns[i];
                    bestRecord = record;
                }
            }
            return best;
        }

        private static List<SkillDef> VisibleSkills()
        {
            tmpSkills.Clear();
            foreach (SkillDef skill in DefDatabase<SkillDef>.AllDefsListForReading)
            {
                if (skill.pawnCreatorSummaryVisible)
                {
                    tmpSkills.Add(skill);
                }
            }
            return tmpSkills;
        }

        private static void MeasureLabels()
        {
            if (levelLabelWidth() >= 0f)
            {
                return;
            }
            GameFont font = Text.Font;
            Text.Font = GameFont.Small;
            foreach (SkillDef skill in DefDatabase<SkillDef>.AllDefsListForReading)
            {
                levelLabelWidth() = Mathf.Max(levelLabelWidth(), Text.CalcSize(skill.skillLabel.CapitalizeFirst()).x);
            }
            Text.Font = font;
        }
    }
}
