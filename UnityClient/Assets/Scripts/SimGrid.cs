namespace SundayServiceKart
{
    // Six staggered pairs. Early seats share the back rows, so a family
    // starts together with the field ahead. Every nose waits behind the line.
    // Both columns sit where a child who only holds the gas still meets the
    // centre ramps and the outer turbo lanes. Keep the browser's
    // starting-grid.js in step with these numbers.
    public static class SimGrid
    {
        public const float Front = 3, Row = 5.4f, Step = 1.8f, Column = 2.6f;
        // Room for the whole grid and a walk around its last row.
        public const float Depth = 38;

        public static void Slot(int seat, int count, out float distance, out float lane)
        {
            distance = -Front - Row*((count-1)/2 - seat/2) - Step*(1-seat%2);
            lane = seat%2 == 0 ? -Column : Column;
        }

        // Finishers coast under the arch side by side, all on the pavement.
        public static float FinishLane(int seat) => (seat%2 == 0 ? -1 : 1)*(.9f + 1.1f*(seat/2));

        // The quickest visitors line up at the front, so the field stretches
        // out on lap one instead of squeezing into the first bend. One rival
        // starts right beside the family and keeps up with a good driver.
        public static float Pace(int seat, int humans, int count, float tempo)
        {
            if (seat == humans) return .933f + .017f*tempo;
            float ahead = count > humans + 1 ? (seat-humans)/(float)(count-humans-1) : 1;
            return .835f + .075f*ahead + .04f*tempo;
        }
    }
}
