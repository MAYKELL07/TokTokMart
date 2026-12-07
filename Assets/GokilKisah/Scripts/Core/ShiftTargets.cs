using UnityEngine;

namespace GokilKisah
{
    public enum ShiftFocus { Warmup, Rush, Restock, Cleanup, Chaos }
    public readonly struct ShiftTargets
    {
        public readonly int serve,stock,clean;
        public readonly float workloadSeconds,duration;
        public readonly ShiftFocus focus;
        public int taskCount=>serve+stock+clean;
        readonly ShiftPlan plan;
        public string Title=>plan.title;
        public string Hint=>plan.hint;
        public float ArrivalScale=>focus==ShiftFocus.Rush?.72f:focus==ShiftFocus.Cleanup?1.25f:focus==ShiftFocus.Restock?1.1f:.95f;
        public int SpillEvery=>focus==ShiftFocus.Cleanup?2:focus==ShiftFocus.Chaos?3:focus==ShiftFocus.Rush?8:6;
        public ShiftTargets(int shift)
        {
            int level = Mathf.Clamp(shift, 1, ShiftPlan.Count);
            int tasks = level <= 4 ? level + 4 : 8 + Mathf.Min(10, (level - 3) / 2);
            plan = ShiftPlan.For(level);
            focus = level % 5 == 0 ? ShiftFocus.Chaos : level switch
            {
                1 => ShiftFocus.Warmup,
                2 or 7 or 11 or 14 or 17 or 19 or 21 or 24 or 26 or 31 => ShiftFocus.Rush,
                3 or 8 or 12 or 16 or 22 or 27 or 32 => ShiftFocus.Restock,
                4 or 9 or 13 or 18 or 23 or 28 => ShiftFocus.Cleanup,
                6 or 29 => ShiftFocus.Chaos,
                _ => (ShiftFocus)(1 + (level - 2) % 4)
            };
            float service=focus==ShiftFocus.Rush?.65f:focus==ShiftFocus.Restock||focus==ShiftFocus.Cleanup?.35f:.45f;
            float stocking=focus==ShiftFocus.Restock?.50f:focus==ShiftFocus.Cleanup?.15f:focus==ShiftFocus.Rush?.20f:.25f;
            serve=Mathf.Max(3,Mathf.RoundToInt(tasks*service));stock=Mathf.Max(1,Mathf.RoundToInt(tasks*stocking));
            clean=Mathf.Max(1,tasks-serve-stock);stock=Mathf.Max(1,tasks-serve-clean);
            if (level <= 2) stock = 0;
            if (level == 1) clean = 0;
            workloadSeconds=serve*8+stock*16+clean*12;
            duration = Mathf.Max(136 + Mathf.Min(level - 1, 4) * 15, workloadSeconds * 1.12f + 24)
                + (level % 5 == 0 ? 32 : focus == ShiftFocus.Rush && level > 4 ? -10 : 0);
            duration = Mathf.Max(duration, workloadSeconds + 12);
        }
    }
}
